using WikiGuesser.Server.Interfaces.Services;

namespace WikiGuesser.Server.Services;

// Tops up the article cache in the background so that players do not wait for it
public class ArticleCacheWarmupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ArticleCacheWarmupService> _logger;

    public ArticleCacheWarmupService(IServiceScopeFactory scopeFactory, ILogger<ArticleCacheWarmupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            // Games live in memory, so lobbies from before a restart are dead
            await scope.ServiceProvider.GetRequiredService<ILobbyService>().CloseAllLobbies();
            var wikipediaService = scope.ServiceProvider.GetRequiredService<IWikipediaService>();
            await wikipediaService.PopulateCacheAsync(cancellationToken: stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Article cache warm-up failed");
        }
    }
}
