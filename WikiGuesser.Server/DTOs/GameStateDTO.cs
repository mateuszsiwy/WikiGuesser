namespace WikiGuesser.Server.DTOs;

// Everything a client needs to draw the game; sent on every change
public class GameStateDTO
{
    public Guid LobbyId { get; set; }
    public long Version { get; set; } // states may arrive out of order; the highest version is current
    public string Phase { get; set; } // playing, result, finished
    public int Round { get; set; }
    public int TotalRounds { get; set; }
    public double SecondsLeft { get; set; }
    public string ArticleName { get; set; }
    public string Summary { get; set; }
    public string? Weather { get; set; }
    public string? Timezone { get; set; }
    public LocationDTO? Answer { get; set; } // only once the round is over
    public List<GamePlayerDTO> Players { get; set; } = new();
}

public class GamePlayerDTO
{
    public string UserName { get; set; }
    public int Score { get; set; }
    public bool Submitted { get; set; }
    public bool Online { get; set; }
    public GuessDTO? Guess { get; set; } // only once the round is over
}

public class GuessDTO
{
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? Distance { get; set; }
    public int Points { get; set; }
}
