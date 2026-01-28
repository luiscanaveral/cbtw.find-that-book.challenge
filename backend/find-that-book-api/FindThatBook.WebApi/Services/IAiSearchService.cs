using FindThatBook.Models;

namespace FindThatBook.Services;

public interface IAiSearchService
{
    Task<AiRankingResponse> AskRankCandidates(string prompt);
    string ServiceName { get; }
}
