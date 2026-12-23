using Microsoft.AspNetCore.Mvc;
using WikiGuesser.Server.DTOs;
using WikiGuesser.Server.Interfaces.Services;
using WikiGuesser.Server.Services;

namespace WikiGuesser.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LobbyController : ControllerBase
{
    private readonly ILobbyService _lobbyService;
    private readonly GameSessionService _games;

    public LobbyController(ILobbyService lobbyService, GameSessionService games)
    {
        _lobbyService = lobbyService;
        _games = games;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<LobbyDTO>>> GetLobbies() => Ok(await _lobbyService.GetLobbies());

    [HttpGet("{lobbyId}/gamestate")]
    public ActionResult<GameStateDTO> GetGameState(Guid lobbyId)
    {
        var state = _games.GetState(lobbyId);
        return state == null ? NotFound() : Ok(state);
    }
}
