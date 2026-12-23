using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.AspNetCore.SignalR;
using WikiGuesser.Server.DTOs;
using WikiGuesser.Server.Hubs;
using WikiGuesser.Server.Interfaces.Services;
using WikiGuesser.Server.Models;

namespace WikiGuesser.Server.Services;

// Runs online games: the server owns the rounds, the clock and the scoring
public class GameSessionService
{
    private const int TotalRounds = 5;
    private static readonly TimeSpan RoundLength = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan SubmitGrace = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ResultLength = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ReconnectGrace = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan FinishedLifetime = TimeSpan.FromMinutes(5);

    private readonly ConcurrentDictionary<Guid, Session> _sessions = new();
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<LobbyHub> _hub;
    private readonly UserConnectionService _connections;
    private readonly ILogger<GameSessionService> _logger;

    public GameSessionService(IServiceScopeFactory scopeFactory, IHubContext<LobbyHub> hub,
        UserConnectionService connections, ILogger<GameSessionService> logger)
    {
        _scopeFactory = scopeFactory;
        _hub = hub;
        _connections = connections;
        _logger = logger;
    }

    // All fields are guarded by lock (session)
    private class Session
    {
        public Guid LobbyId;
        public string Phase = "playing";
        public int Round;
        public long Version;
        public DateTime EndsAt;
        public WikipediaArticle Article = null!;
        public Dictionary<string, SessionPlayer> Players = new();
        public TaskCompletionSource RoundDone = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void FinishRoundIfComplete()
        {
            var online = Players.Values.Where(p => p.Online).ToList();
            if (Phase == "playing" && online.All(p => p.Guess != null)) RoundDone.TrySetResult();
        }
    }

    private class SessionPlayer
    {
        public bool Online;
        public int Score;
        public GuessDTO? Guess;
    }

    public void Start(LobbyDTO lobby, WikipediaArticle firstArticle)
    {
        var session = new Session
        {
            LobbyId = lobby.LobbyId,
            Players = lobby.Players.ToDictionary(p => p.UserName,
                p => new SessionPlayer { Online = _connections.IsConnected(p.UserName) })
        };
        BeginRound(session, 1, firstArticle);
        _sessions[lobby.LobbyId] = session;
        _ = RunAsync(session);
    }

    public GameStateDTO? GetState(Guid lobbyId) =>
        _sessions.TryGetValue(lobbyId, out var session) ? Snapshot(session) : null;

    public async Task<GameStateDTO> Join(Guid lobbyId, string username)
    {
        if (!_sessions.TryGetValue(lobbyId, out var session))
            throw new HubException("This game is over or does not exist.");
        lock (session)
        {
            if (!session.Players.TryGetValue(username, out var player))
                throw new HubException("You are not a player in this game.");
            player.Online = true;
        }
        await Broadcast(session);
        return Snapshot(session);
    }

    public async Task Submit(Guid lobbyId, string username, int round, double? latitude, double? longitude)
    {
        if (!_sessions.TryGetValue(lobbyId, out var session)) return;
        lock (session)
        {
            if (session.Phase != "playing" || session.Round != round ||
                !session.Players.TryGetValue(username, out var player) || player.Guess != null) return;

            player.Guess = Score(session.Article, latitude, longitude);
            session.FinishRoundIfComplete();
        }
        await Broadcast(session);
    }

    // A player who is gone no longer holds up the others
    public async Task PlayerOffline(string username, Guid? lobbyId = null)
    {
        foreach (var session in _sessions.Values)
        {
            if (lobbyId != null && session.LobbyId != lobbyId) continue;
            lock (session)
            {
                if (!session.Players.TryGetValue(username, out var player) || !player.Online) continue;
                player.Online = false;
                session.FinishRoundIfComplete();
            }
            await Broadcast(session);
        }
    }

    // Leaves room for a page refresh before the player is removed from a waiting lobby
    public async Task LeaveLobbiesUnlessReconnected(string username)
    {
        try
        {
            await Task.Delay(ReconnectGrace);
            if (_connections.IsConnected(username)) return;

            using var scope = _scopeFactory.CreateScope();
            var lobbies = scope.ServiceProvider.GetRequiredService<ILobbyService>();
            foreach (var lobby in await lobbies.LeaveWaitingLobbies(username))
                await _hub.Clients.All.SendAsync("LobbyUpdated", lobby);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove a disconnected player from lobbies");
        }
    }

    private async Task RunAsync(Session session)
    {
        try
        {
            while (true)
            {
                await Broadcast(session);
                await Task.WhenAny(session.RoundDone.Task, Task.Delay(RoundLength + SubmitGrace));

                bool lastRound;
                lock (session)
                {
                    foreach (var player in session.Players.Values)
                    {
                        player.Guess ??= new GuessDTO();
                        player.Score += player.Guess.Points;
                    }
                    session.Phase = "result";
                    session.EndsAt = DateTime.UtcNow + ResultLength;
                    lastRound = session.Round == TotalRounds || session.Players.Values.All(p => !p.Online);
                }
                await Broadcast(session);

                var pause = Task.Delay(ResultLength);
                var next = lastRound ? null : await GetArticle();
                await pause;
                if (next == null) break;
                BeginRound(session, session.Round + 1, next);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Game {LobbyId} ended early", session.LobbyId);
        }

        await Finish(session);
    }

    private async Task Finish(Session session)
    {
        Dictionary<string, int> scores;
        lock (session)
        {
            session.Phase = "finished";
            scores = session.Players.ToDictionary(p => p.Key, p => p.Value.Score);
        }

        try
        {
            await Broadcast(session);
            using var scope = _scopeFactory.CreateScope();
            var lobby = await scope.ServiceProvider.GetRequiredService<ILobbyService>()
                .EndGame(session.LobbyId, scores);
            await _hub.Clients.All.SendAsync("LobbyUpdated", lobby);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save the result of game {LobbyId}", session.LobbyId);
        }

        await Task.Delay(FinishedLifetime);
        _sessions.TryRemove(session.LobbyId, out _);
    }

    private static void BeginRound(Session session, int round, WikipediaArticle article)
    {
        lock (session)
        {
            session.Round = round;
            session.Article = article;
            session.Phase = "playing";
            session.EndsAt = DateTime.UtcNow + RoundLength;
            session.RoundDone = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            foreach (var player in session.Players.Values) player.Guess = null;
        }
    }

    private async Task<WikipediaArticle> GetArticle()
    {
        using var scope = _scopeFactory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IWikipediaService>().GetRandomArticleAsync();
    }

    private Task Broadcast(Session session) =>
        _hub.Clients.Group(session.LobbyId.ToString()).SendAsync("GameState", Snapshot(session));

    private static GameStateDTO Snapshot(Session session)
    {
        lock (session)
        {
            var revealed = session.Phase != "playing";
            var article = session.Article;
            return new GameStateDTO
            {
                LobbyId = session.LobbyId,
                Version = ++session.Version,
                Phase = session.Phase,
                Round = session.Round,
                TotalRounds = TotalRounds,
                SecondsLeft = Math.Max(0, (session.EndsAt - DateTime.UtcNow).TotalSeconds),
                ArticleName = article.ArticleName,
                Summary = article.Summary,
                Weather = article.Weather,
                Timezone = article.Timezone,
                Answer = revealed
                    ? new LocationDTO
                    {
                        Latitude = article.Location.Latitude,
                        Longitude = article.Location.Longitude,
                        CountryName = article.Location.CountryName
                    }
                    : null,
                Players = session.Players.Select(p => new GamePlayerDTO
                {
                    UserName = p.Key,
                    Score = p.Value.Score,
                    Online = p.Value.Online,
                    Submitted = p.Value.Guess != null,
                    Guess = revealed ? p.Value.Guess : null
                }).ToList()
            };
        }
    }

    private static GuessDTO Score(WikipediaArticle article, double? latitude, double? longitude)
    {
        if (latitude is not (>= -90 and <= 90) || longitude is not (>= -180 and <= 180)) return new GuessDTO();

        static double Rad(double degrees) => degrees * Math.PI / 180;
        var lat = double.Parse(article.Location.Latitude, CultureInfo.InvariantCulture);
        var lng = double.Parse(article.Location.Longitude, CultureInfo.InvariantCulture);
        var a = Math.Pow(Math.Sin(Rad(lat - latitude.Value) / 2), 2) +
                Math.Cos(Rad(lat)) * Math.Cos(Rad(latitude.Value)) *
                Math.Pow(Math.Sin(Rad(lng - longitude.Value) / 2), 2);
        var distance = 6371 * 2 * Math.Asin(Math.Min(1, Math.Sqrt(a)));

        return new GuessDTO
        {
            Latitude = latitude,
            Longitude = longitude,
            Distance = distance,
            // Keep in sync with wikiguesser.client/src/utils/geo.js
            Points = (int)Math.Max(0, Math.Round(10000 - distance * 5))
        };
    }
}
