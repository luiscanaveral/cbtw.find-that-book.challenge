using FindThatBook.Models;

namespace FindThatBook.Services;

public interface IAiSearchOrchestrator
{
    Task<AiRankingResponse> Rank(string prompt);
}

public class AiSearchOrchestrator : IAiSearchOrchestrator
{
    private readonly IEnumerable<IAiSearchService> _aiServices;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AiSearchOrchestrator> _logger;

    public AiSearchOrchestrator(
        IEnumerable<IAiSearchService> aiServices,
        IConfiguration configuration,
        ILogger<AiSearchOrchestrator> logger)
    {
        _aiServices = aiServices;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<AiRankingResponse> Rank(string prompt)
    {
        var primaryServiceName = _configuration["LLM_PROVIDER"];
        var services = _aiServices.ToList();

        // 1. Identify Primary Service
        var primaryService = services.FirstOrDefault(s => s.ServiceName.Equals(primaryServiceName, StringComparison.OrdinalIgnoreCase));

        if (primaryService != null)
        {
            try
            {
                _logger.LogInformation("Attempting search with Primary Service: {Service}", primaryService.ServiceName);
                var result = await primaryService.AskRankCandidates(prompt);
                if (IsValidResult(result)) return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Primary Service {Service} failed.", primaryService.ServiceName);
            }
        }
        else
        {
            _logger.LogWarning("Configured LLM_PROVIDER '{Provider}' not found or not registered.", primaryServiceName);
        }

        // 2. Fallback to other services
        foreach (var service in services.Where(s => s != primaryService))
        {
            try
            {
                _logger.LogInformation("Falling back to Service: {Service}", service.ServiceName);
                var result = await service.AskRankCandidates(prompt);
                if (IsValidResult(result)) return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fallback Service {Service} failed.", service.ServiceName);
            }
        }

        throw new Exception("All AI services failed.");
    }

    private bool IsValidResult(AiRankingResponse response)
    {
        return response?.Rankings != null && response.Rankings.Any();
    }
}
