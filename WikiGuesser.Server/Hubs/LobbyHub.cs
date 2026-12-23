using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using WikiGuesser.Server.DTOs;
using WikiGuesser.Server.Interfaces.Services;
using WikiGuesser.Server.Models;
using WikiGuesser.Server.Services;

namespace WikiGuesser.Server.Hubs;

[Authorize]
public class LobbyHub : Hub
{
    private const int MaxMessageLength = 500;
    private readonly UserConnectionService _connections;
    private readonly GameSessionService _games;
    private readonly ILobbyService _lobbyService;
    private readonly IChatService _chatService;
    private readonly IUserService _userService;
    private readonly IWikipediaService _wikipediaService;

    public LobbyHub(UserConnectionService connections, GameSessionService games, ILobbyService lobbyService,
        IChatService chatService, IUserService userService, IWikipediaService wikipediaService)
    {
        _connections = connections;
        _games = games;
        _lobbyService = lobbyService;
        _chatService = chatService;
        _userService = userService;
        _wikipediaService = wikipediaService;
    }

    private string Username => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                               ?? throw new HubException("You are not signed in.");

    public override async Task OnConnectedAsync()
    {
        _connections.AddConnection(Username, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // False when the player still has another tab open
        if (_connections.RemoveConnection(Username, Context.ConnectionId))
        {
            await _games.PlayerOffline(Username);
            _ = _games.LeaveLobbiesUnlessReconnected(Username);
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task<LobbyDTO> CreateLobby(string lobbyName)
    {
        var lobby = await _lobbyService.CreateLobby(lobbyName, Username);
        await LeaveOtherLobbies(lobby.LobbyId);
        await Groups.AddToGroupAsync(Context.ConnectionId, lobby.LobbyId.ToString());
        await LobbyUpdated(lobby);
        return lobby;
    }

    public async Task<LobbyDTO> JoinLobby(Guid lobbyId)
    {
        var lobby = await _lobbyService.JoinLobby(lobbyId, Username);
        await LeaveOtherLobbies(lobbyId);
        await Groups.AddToGroupAsync(Context.ConnectionId, lobbyId.ToString());
        await LobbyUpdated(lobby);
        return lobby;
    }

    public async Task LeaveLobby(Guid lobbyId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, lobbyId.ToString());
        await LobbyUpdated(await _lobbyService.LeaveLobby(lobbyId, Username));
    }

    public async Task SetReady(Guid lobbyId, bool ready) =>
        await LobbyUpdated(await _lobbyService.SetReadyStatus(lobbyId, Username, ready));

    public async Task StartGame(Guid lobbyId)
    {
        WikipediaArticle article;
        try
        {
            article = await _wikipediaService.GetRandomArticleAsync();
        }
        catch (Exception)
        {
            throw new HubException("Could not load an article. Try again in a moment.");
        }

        var lobby = await _lobbyService.StartGame(lobbyId, Username);
        _games.Start(lobby, article);
        await LobbyUpdated(lobby);
        await Clients.Group(lobbyId.ToString()).SendAsync("GameStarted", lobbyId);
    }

    public async Task<GameStateDTO> JoinGame(Guid lobbyId)
    {
        var state = await _games.Join(lobbyId, Username);
        await Groups.AddToGroupAsync(Context.ConnectionId, lobbyId.ToString());
        return state;
    }

    public async Task LeaveGame(Guid lobbyId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, lobbyId.ToString());
        await _games.PlayerOffline(Username, lobbyId);
    }

    public Task SubmitGuess(Guid lobbyId, int round, double? latitude, double? longitude) =>
        _games.Submit(lobbyId, Username, round, latitude, longitude);

    public async Task SendLobbyMessage(Guid lobbyId, string message)
    {
        message = message?.Trim() ?? "";
        if (message.Length is 0 or > MaxMessageLength)
            throw new HubException($"A message must have 1 to {MaxMessageLength} characters.");

        var lobby = await _lobbyService.GetLobby(lobbyId);
        if (lobby.Players.All(p => p.UserName != Username))
            throw new HubException("You are not in this lobby.");

        var user = await _userService.GetUser(Username);
        await _chatService.saveMessage(new Message
        {
            MessageId = Guid.NewGuid(),
            ChatId = lobby.ChatId,
            SenderId = user.Id,
            MessageText = message,
            CreatedAt = DateTime.UtcNow
        });
        await Clients.Group(lobbyId.ToString()).SendAsync("ReceiveLobbyMessage", Username, message);
    }

    private async Task LeaveOtherLobbies(Guid current)
    {
        foreach (var lobby in await _lobbyService.LeaveWaitingLobbies(Username, current))
            await LobbyUpdated(lobby);
    }

    private Task LobbyUpdated(LobbyDTO lobby) => Clients.All.SendAsync("LobbyUpdated", lobby);
}
