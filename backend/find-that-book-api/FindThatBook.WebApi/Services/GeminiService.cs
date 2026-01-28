

using FindThatBook.Models;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FindThatBook.Services;

public interface IGeminiService
{
    Task<AiRankingResponse> AskRankCandidates(string prompt);
}

public class GeminiService : IGeminiService, IAiSearchService
{
    public string ServiceName => "GeminiService";
    private readonly ILogger<GeminiService> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public GeminiService(ILogger<GeminiService> logger, HttpClient httpClient, IConfiguration configuration)
    {
        _logger = logger;
        _httpClient = httpClient;
        _apiKey = configuration["GEMINI_API_KEY"] ?? throw new ArgumentNullException("GEMINI_API_KEY");
    }

    public async Task<AiRankingResponse> AskRankCandidates(string prompt)
    {
        var requestBody = new
        {
            contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
            generationConfig = new
            {
                temperature = 0.2,
                maxOutputTokens = 2000
            }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={_apiKey}";
        var response = await _httpClient.PostAsJsonAsync(url, requestBody);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError("Gemini API error: {Error}", error);
            throw new Exception($"Gemini API error: {response.StatusCode}");
        }

        var content = await response.Content.ReadAsStringAsync();
        var jsonResponse = JObject.Parse(content);

        var textContent = jsonResponse["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString();

        if (string.IsNullOrEmpty(textContent))
        {
            _logger.LogWarning("Empty response from Gemini");
            return new AiRankingResponse();
        }

        // Clean up response (remove markdown if present)
        textContent = CleanJsonResponse(textContent);

        _logger.LogDebug("AI Response: {Response}", textContent);

        var rankingResponse = JsonConvert.DeserializeObject<AiRankingResponse>(textContent);
        return rankingResponse ?? new AiRankingResponse();
    }
    private string CleanJsonResponse(string text)
    {
        text = text.Trim();

        // Remove markdown code blocks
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
