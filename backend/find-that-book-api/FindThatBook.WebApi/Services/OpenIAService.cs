
using FindThatBook.Models;

using Newtonsoft.Json;

using OpenAI;
using OpenAI.Chat;
//using Microsoft.Extensions.AI;

namespace FindThatBook.Services;

//

public interface IOpenIAService
{
    Task<string> Ask(string prompt);
    Task<AiRankingResponse> AskRankCandidates(string prompt);
}

public class OpenIAService : IOpenIAService, IAiSearchService
{
    public string ServiceName => "OpenIAService";

    private readonly ILogger<OpenIAService> _logger;
    private readonly ChatClient _chat;
    public OpenIAService(ILogger<OpenIAService> logger, IConfiguration config)
    {
        _logger = logger;

        var apiKey = config["OPENAI_API_KEY"] ?? throw new ArgumentNullException("OPENAI_API_KEY");
        _chat = new ChatClient(
           model: "gpt-4.1-mini",
           apiKey: apiKey
       );
    }
    public async Task<string> Ask(string prompt)
    {
        var response = await _chat.CompleteChatAsync(prompt);
        return response.Value.Content[0].Text;
    }

    public async Task<AiRankingResponse> AskRankCandidates(string prompt)
    {
        var response = await _chat.CompleteChatAsync(prompt);
        var responseContent = response.Value.Content[0].Text;
        if (string.IsNullOrEmpty(responseContent))
        {
            _logger.LogWarning("Empty response from Gemini");
            return new AiRankingResponse();
        }
        var result = JsonConvert.DeserializeObject<AiRankingResponse>(responseContent);
        return result ?? throw new InvalidOperationException("AskRankCandidates returned null or invalid JSON.");
    }
}
