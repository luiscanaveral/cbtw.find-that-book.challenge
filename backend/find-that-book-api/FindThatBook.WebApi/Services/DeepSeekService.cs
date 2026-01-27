using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

using FindThatBook.Models;


namespace FindThatBook.Services;

public interface IDeepSeekService
{
    Task AskRankCandidates(string prompt);
}

//sk-7741129353544af7a4e445c492adfb91
public class DeepSeekService : IDeepSeekService
{
    private readonly ILogger<DeepSeekService> _logger;
    private readonly HttpClient _httpClient;

    private const string _apiUrl = "https://api.deepseek.com/chat/completions";

    public DeepSeekService(HttpClient httpClient, ILogger<DeepSeekService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _httpClient = httpClient;
        var apiKey = configuration["DEEPSEEK_API_KEY"] ?? throw new ArgumentNullException("DEEPSEEK_API_KEY");
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task AskRankCandidates(string prompt)
    {
        var requestBody = new DeepSeekRequest
        {
            Messages = new List<Message>
            {
                new Message { Role = "user", Content = prompt }
            }
        };

        var json = JsonSerializer.Serialize(requestBody, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(_apiUrl, content);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<DeepSeekResponse>(responseJson, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        //return result?.Choices.FirstOrDefault()?.Message.Content ?? "No response";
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
