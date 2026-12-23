using WikiGuesser.Server.DTOs;
using WikiGuesser.Server.Models;

namespace WikiGuesser.Server.Interfaces.Services;

public interface ILobbyService
{
    Task<List<LobbyDTO>> GetLobbies();
    Task<LobbyDTO> GetLobby(Guid id);
    Task<LobbyDTO> CreateLobby(string name, string username);
    Task<LobbyDTO> JoinLobby(Guid lobbyId, string username);
    Task<LobbyDTO> LeaveLobby(Guid lobbyId, string username);
    Task<List<LobbyDTO>> LeaveWaitingLobbies(string username, Guid? except = null);
    Task<LobbyDTO> SetReadyStatus(Guid lobbyId, string username, bool ready);
    Task<LobbyDTO> StartGame(Guid lobbyId, string username);
    Task<LobbyDTO> EndGame(Guid lobbyId, IReadOnlyDictionary<string, int> scores);
    Task CloseAllLobbies();
}
