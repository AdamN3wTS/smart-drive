using api.IServices;

namespace api.Services;

// działa w tle przez cały czas życia aplikacji i wysyła pliki do AI po jednym
public class AiWorker : BackgroundService
{
    private const int MaxAttempts = 3;
    private readonly AiQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AiWorker> _logger;

    public AiWorker(AiQueue queue,IServiceScopeFactory scopeFactory,ILogger<AiWorker> logger)
    {
        _queue=queue;
        _scopeFactory=scopeFactory;
        _logger=logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in _queue.ReadAllAsync(stoppingToken))
        {
            for (var attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    // worker żyje cały czas, więc dla każdego zadania bierze świeży serwis
                    using var scope = _scopeFactory.CreateScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<IAiService>();
                    await aiService.AddFile(job.FileUrl,job.FileId,job.ContentType,job.UserId);
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,"Plik {FileId}: próba {Attempt}/{Max} nieudana",job.FileId,attempt,MaxAttempts);
                    if (attempt < MaxAttempts)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(10 * attempt),stoppingToken);
                    }
                }
            }
        }
    }
}
