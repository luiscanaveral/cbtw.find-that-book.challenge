using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using FindThatBook.Models;


namespace FindThatBook.Services;

public interface IDeepSeekService
{
    Task<AiRankingResponse> AskRankCandidates(string prompt);
}

//sk-7741129353544af7a4e445c492adfb91
public class DeepSeekService : IDeepSeekService, IAiSearchService
{
    private readonly ILogger<DeepSeekService> _logger;
    private readonly HttpClient _httpClient;
    public string ServiceName => "DeepSeekService";

    private const string _apiUrl = "https://api.deepseek.com/chat/completions";

    public DeepSeekService(HttpClient httpClient, ILogger<DeepSeekService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _httpClient = httpClient;
        var apiKey = configuration["DEEPSEEK_API_KEY"] ?? throw new ArgumentNullException("DEEPSEEK_API_KEY");
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }


    public async Task<AiRankingResponse> AskRankCandidates(string prompt)
    {
        var requestBody = new DeepSeekRequest
        {
            Messages = new List<Message>
            {
                new Message { Role = "user", Content = prompt }
            }
        };

        var json = System.Text.Json.JsonSerializer.Serialize(requestBody, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(_apiUrl, content);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogError("DeepSeek API error: {Error}", error);
            throw new Exception($"DeepSeek API error: {response.StatusCode}");
        }

        var responseJson = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<DeepSeekResponse>(responseJson, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        var textContent = result?.Choices.FirstOrDefault()?.Message.Content;

        if (string.IsNullOrEmpty(textContent))
        {
            _logger.LogWarning("Empty response from DeepSeek");
            return new AiRankingResponse();
        }

        textContent = CleanJsonResponse(textContent);
        _logger.LogDebug("DeepSeek Response: {Response}", textContent);

        try
        {
            var rankingResponse = Newtonsoft.Json.JsonConvert.DeserializeObject<AiRankingResponse>(textContent);
            return rankingResponse ?? new AiRankingResponse();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deserialize DeepSeek response");
            return new AiRankingResponse(); // Or throw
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

public class DeepSeekRequest
{
    public string Model { get; set; } = "deepseek-chat";
    public List<Message> Messages { get; set; } = new();
}

public class Message
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class DeepSeekResponse
{
    public List<Choice> Choices { get; set; } = new();
}

public class Choice
{
    public Message Message { get; set; } = new();
}
