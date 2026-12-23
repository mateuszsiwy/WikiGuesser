using Microsoft.AspNetCore.SignalR;
using WikiGuesser.Server.DTOs;
using WikiGuesser.Server.Interfaces.Repositories;
using WikiGuesser.Server.Interfaces.Services;
using WikiGuesser.Server.Models;

namespace WikiGuesser.Server.Services;

// Rule violations are HubExceptions because SignalR passes only their messages to the client
public class LobbyService : ILobbyService
{
    private const int MaxNameLength = 40;
    private readonly ILobbyRepository _lobbyRepository;

    public LobbyService(ILobbyRepository lobbyRepository)
    {
        _lobbyRepository = lobbyRepository;
    }

    public async Task<List<LobbyDTO>> GetLobbies() =>
        (await _lobbyRepository.GetLobbiesAsync()).Select(ToDto).ToList();

    public async Task<LobbyDTO> GetLobby(Guid id) => ToDto(await FindLobby(id));

    public async Task<LobbyDTO> CreateLobby(string name, string username)
    {
        name = name?.Trim() ?? "";
        if (name.Length is 0 or > MaxNameLength)
            throw new HubException($"Lobby name must have 1 to {MaxNameLength} characters.");

        var user = await _lobbyRepository.GetUserAsync(username) ?? throw new HubException("User not found.");
        var lobby = new Lobby
        {
            LobbyId = Guid.NewGuid(),
            Name = name,
            OwnerId = user.Id,
            CreatedAt = DateTime.UtcNow,
            IsActive = true,
            GameState = GameState.WaitingForPlayers,
            Chat = new Chat
            {
                ChatId = Guid.NewGuid(),
                ChatName = name,
                CreatedAt = DateTime.UtcNow,
                Messages = new List<Message>()
            },
            Players = new List<Player> { new() { PlayerId = Guid.NewGuid(), UserId = user.Id, User = user } }
        };
        await _lobbyRepository.AddLobbyAsync(lobby);
        return ToDto(lobby);
    }

    public async Task<LobbyDTO> JoinLobby(Guid lobbyId, string username)
    {
        var lobby = await FindLobby(lobbyId);
        if (lobby.Players.Any(p => p.User.UserName == username)) return ToDto(lobby);
        if (!lobby.IsActive) throw new HubException("This lobby is closed.");
        if (lobby.GameState != GameState.WaitingForPlayers)
            throw new HubException("This game has already started.");

        var user = await _lobbyRepository.GetUserAsync(username) ?? throw new HubException("User not found.");
        await _lobbyRepository.AddPlayerAsync(new Player
        {
            PlayerId = Guid.NewGuid(),
            UserId = user.Id,
            LobbyId = lobbyId
        });
        return ToDto(await FindLobby(lobbyId));
    }

    public async Task<LobbyDTO> LeaveLobby(Guid lobbyId, string username) =>
        await Leave(await FindLobby(lobbyId), username);

    public async Task<List<LobbyDTO>> LeaveWaitingLobbies(string username, Guid? except = null)
    {
        var left = new List<LobbyDTO>();
        foreach (var lobby in await _lobbyRepository.GetWaitingLobbiesOfUserAsync(username))
            if (lobby.LobbyId != except)
                left.Add(await Leave(lobby, username));
        return left;
    }

    private async Task<LobbyDTO> Leave(Lobby lobby, string username)
    {
        var player = lobby.Players.FirstOrDefault(p => p.User.UserName == username);
        if (player == null) return ToDto(lobby);

        lobby.Players.Remove(player);
        if (lobby.Players.Count == 0) lobby.IsActive = false;
        else if (lobby.OwnerId == player.UserId) lobby.OwnerId = lobby.Players.First().UserId;

        await _lobbyRepository.RemovePlayerAsync(player);
        return ToDto(lobby);
    }

    public async Task<LobbyDTO> SetReadyStatus(Guid lobbyId, string username, bool ready)
    {
        var lobby = await FindLobby(lobbyId);
        var player = lobby.Players.FirstOrDefault(p => p.User.UserName == username)
                     ?? throw new HubException("You are not in this lobby.");
        player.IsReady = ready;
        await _lobbyRepository.SaveChangesAsync();
        return ToDto(lobby);
    }

    public async Task<LobbyDTO> StartGame(Guid lobbyId, string username)
    {
        var lobby = await FindLobby(lobbyId);
        if (!lobby.IsActive || lobby.GameState != GameState.WaitingForPlayers)
            throw new HubException("This game has already started.");
        if (lobby.Players.FirstOrDefault(p => p.UserId == lobby.OwnerId)?.User.UserName != username)
            throw new HubException("Only the lobby owner can start the game.");
        if (!lobby.Players.All(p => p.IsReady))
            throw new HubException("All players must be ready.");

        lobby.GameState = GameState.InProgress;
        await _lobbyRepository.SaveChangesAsync();
        return ToDto(lobby);
    }

    public async Task<LobbyDTO> EndGame(Guid lobbyId, IReadOnlyDictionary<string, int> scores)
    {
        var lobby = await FindLobby(lobbyId);
        foreach (var player in lobby.Players)
            if (scores.TryGetValue(player.User.UserName!, out var score))
                player.Score = score;
        lobby.GameState = GameState.Finished;
        lobby.IsActive = false;
        await _lobbyRepository.SaveChangesAsync();
        return ToDto(lobby);
    }

    public Task CloseAllLobbies() => _lobbyRepository.CloseAllLobbiesAsync();

    private async Task<Lobby> FindLobby(Guid id) =>
        await _lobbyRepository.GetLobbyAsync(id) ?? throw new HubException("Lobby not found.");

    private static LobbyDTO ToDto(Lobby lobby) => new()
    {
        LobbyId = lobby.LobbyId,
        Name = lobby.Name,
        OwnerId = lobby.OwnerId,
        IsActive = lobby.IsActive,
        GameState = lobby.GameState.ToString(),
        ChatId = lobby.ChatId,
        Players = lobby.Players.Select(p => new PlayerDTO
        {
            PlayerId = p.PlayerId,
            UserId = p.UserId,
            UserName = p.User.UserName!,
            IsReady = p.IsReady,
            Score = p.Score
        }).ToList()
    };
}
