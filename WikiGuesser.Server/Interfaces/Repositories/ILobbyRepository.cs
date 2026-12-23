using Microsoft.AspNetCore.Identity;
using WikiGuesser.Server.Models;

namespace WikiGuesser.Server.Interfaces.Repositories;

public interface ILobbyRepository
{
    Task<List<Lobby>> GetLobbiesAsync();
    Task<List<Lobby>> GetWaitingLobbiesOfUserAsync(string username);
    Task<Lobby?> GetLobbyAsync(Guid id);
    Task AddLobbyAsync(Lobby lobby);
    Task AddPlayerAsync(Player player);
    Task RemovePlayerAsync(Player player);
    Task<IdentityUser?> GetUserAsync(string username);
    Task CloseAllLobbiesAsync();
    Task SaveChangesAsync();
}
