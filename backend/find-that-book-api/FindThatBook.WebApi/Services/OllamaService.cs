using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using FindThatBook.Models;

using Newtonsoft.Json;

using JsonSerializer = System.Text.Json.JsonSerializer;

namespace FindThatBook.Services;

public interface IOllamaService
{
    Task<AiRankingResponse> AskRankCandidates(string prompt);
}

public class OllamaService : IOllamaService, IAiSearchService
{
    public string ServiceName => "OllamaService";
    private readonly ILogger<OllamaService> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _apiUrl;
    private readonly string _model;

    public OllamaService(HttpClient httpClient, ILogger<OllamaService> logger, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _logger = logger;
        _apiUrl = configuration["OLLAMA_API_URL"] ?? "http://localhost:11434/api/chat";
        _model = configuration["OLLAMA_MODEL"] ?? "llama3";
    }

    public async Task<AiRankingResponse> AskRankCandidates(string prompt)
    {
        var requestBody = new
        {
            model = _model,
            messages = new[]
            {
                new { role = "user", content = prompt }
            },
            stream = false
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync(_apiUrl, requestBody);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                _logger.LogError("Ollama API error: {Error}", error);
                throw new Exception($"Ollama API error: {response.StatusCode}");
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<OllamaChatResponse>(responseJson, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

            var textContent = result?.Message?.Content;

            if (string.IsNullOrEmpty(textContent))
            {
                _logger.LogWarning("Empty response from Ollama");
                return new AiRankingResponse();
            }

            textContent = CleanJsonResponse(textContent);
            _logger.LogDebug("Ollama Response: {Response}", textContent);

            var rankingResponse = JsonConvert.DeserializeObject<AiRankingResponse>(textContent);
            return rankingResponse ?? new AiRankingResponse();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to communicate with Ollama or parse response");
            throw;
        }
    }

    private string CleanJsonResponse(string text)
    {
        text = text.Trim();
        if (text.StartsWith("```json"))
        {
            text = text.Substring(7);
        }
        else if (text.StartsWith("```"))
        {
            text = text.Substring(3);
        }

        if (text.EndsWith("```"))
        {
            text = text.Substring(0, text.Length - 3);
        }

        return text.Trim();
    }
}

public class OllamaChatResponse
{
    public OllamaMessage? Message { get; set; }
    public bool Done { get; set; }
}

public class OllamaMessage
{
    public string? Role { get; set; }
    public string? Content { get; set; }
}
