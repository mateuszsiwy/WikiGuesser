using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WikiGuesser.Server.Interfaces.Repositories;
using WikiGuesser.Server.Models;

namespace WikiGuesser.Server.Repositories;

public class LobbyRepository : ILobbyRepository
{
    private readonly WikiGuesserDbContext _context;

    public LobbyRepository(WikiGuesserDbContext context)
    {
        _context = context;
    }

    private IQueryable<Lobby> LobbiesWithPlayers =>
        _context.Lobbies.Include(l => l.Players).ThenInclude(p => p.User);

    public Task<List<Lobby>> GetLobbiesAsync() =>
        LobbiesWithPlayers.Where(l => l.IsActive).ToListAsync();

    public Task<List<Lobby>> GetWaitingLobbiesOfUserAsync(string username) =>
        LobbiesWithPlayers
            .Where(l => l.IsActive && l.GameState == GameState.WaitingForPlayers &&
                        l.Players.Any(p => p.User.UserName == username))
            .ToListAsync();

    public Task<Lobby?> GetLobbyAsync(Guid id) =>
        LobbiesWithPlayers.FirstOrDefaultAsync(l => l.LobbyId == id);

    public async Task AddLobbyAsync(Lobby lobby)
    {
        _context.Lobbies.Add(lobby);
        await _context.SaveChangesAsync();
    }

    public async Task AddPlayerAsync(Player player)
    {
        _context.Players.Add(player);
        await _context.SaveChangesAsync();
    }

    public async Task RemovePlayerAsync(Player player)
    {
        _context.Players.Remove(player);
        await _context.SaveChangesAsync();
    }

    public Task<IdentityUser?> GetUserAsync(string username) =>
        _context.Users.FirstOrDefaultAsync(u => u.UserName == username);

    public Task CloseAllLobbiesAsync() =>
        _context.Lobbies.Where(l => l.IsActive)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.IsActive, false));

    // Saves only the changed columns, so players acting at the same time do not overwrite each other
    public Task SaveChangesAsync() => _context.SaveChangesAsync();
}
