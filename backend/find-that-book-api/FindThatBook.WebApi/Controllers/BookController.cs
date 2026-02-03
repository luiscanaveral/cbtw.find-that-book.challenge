

using FindThatBook.Adapters;
using FindThatBook.Models;
using FindThatBook.Services;
using System.IO.Compression;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc;

namespace FindThatBook.Controllers;
using System.Text.RegularExpressions;

using FindThatBook.Utils;

[ApiController]
[Route("api/[controller]")]
public class BookController : ControllerBase
{
    private readonly ILogger<BookController> _logger;
    private readonly IOpenLibraryService _openLibraryService;
    private readonly IAiSearchOrchestrator _aiSearchOrchestrator;
    private readonly IEmbeddingsService _embeddingsService;
    private readonly IMarkovChainService _markovChainService;

    public BookController(ILogger<BookController> logger,
        IOpenLibraryService openLibraryService,
        IAiSearchOrchestrator aiSearchOrchestrator,
        IEmbeddingsService embeddingsService,
        IMarkovChainService markovChainService
        )
    {
        _logger = logger;
        _openLibraryService = openLibraryService;
        _aiSearchOrchestrator = aiSearchOrchestrator;
        _embeddingsService = embeddingsService;
        _markovChainService = markovChainService;
    }


    /// <summary>
    /// Search for books using RAG (Retrieval Augmented Generation)
    /// </summary>
    /// <param name="request">The search request containing the query text</param>
    /// <returns>A list of up to 5 book candidates ranked by AI with explanations</returns>
    [HttpPost("search")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<BookSearchResponse>> Search([FromBody] BookSearchRequest request)
    {
        var cleanQueryWords = CleanQuery(request.Query);
        var query = string.Join(", ", cleanQueryWords);
        var queryForRanking = string.Join(" ", cleanQueryWords);

        var docs = await _openLibraryService.SearchBooksAsync(query);

        var candidates = OpenLibraryAdapter.ToEnrichedCandidates(docs);

        var prompt = PromptBuilder.Build(query, candidates);

        Console.WriteLine(prompt);
        List<BookCandidate> results;

        try
        {
            var iaRankingResult = await _aiSearchOrchestrator.Rank(prompt);
            results = IAResponseAdapter.MapRankingsToResults(iaRankingResult, candidates);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "All AI services failed. Falling back to local embeddings.");
            results = _embeddingsService.RankCandidates(queryForRanking, candidates);
        }

        _logger.LogInformation($"After ranking results, we filter {results.Count}/{docs.Count()}");


        return Ok(results);
    }

    /// <summary>
    /// Search for books without AI, using local ranking logic
    /// </summary>
    /// <param name="request">The search request containing the query text</param>
    /// <returns>A list of up to 5 book candidates ranked locally</returns>
    [HttpPost("search_no_ia")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<BookSearchResponse>> SearchNoIA([FromBody] BookSearchRequest request)
    {
        var cleanQueryWords = CleanQuery(request.Query);
        var queryForSearch = string.Join(",", cleanQueryWords);
        var queryForRanking = string.Join(" ", cleanQueryWords);

        var docs = await _openLibraryService.SearchBooksAsync(queryForSearch);
        var candidates = OpenLibraryAdapter.ToEnrichedCandidates(docs);

        var results = _embeddingsService.RankCandidates(queryForRanking, candidates);

        _logger.LogInformation($"No-IA search found {results.Count} results");

        return Ok(results);
    }

    /// <summary>
    /// Predict the next word using Markov chains
    /// </summary>
    /// <param name="word">The word to predict from</param>
    /// <returns>The predicted next word</returns>
    [HttpGet("prediction")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<List<string>>> GetNextWord([FromQuery] string word)
    {
        var nextWords = await _markovChainService.GetNextWordAsync(word);
        if (nextWords == null || !nextWords.Any())
        {
            return NoContent();
        }
        return Ok(nextWords);
    }


    /// <summary>
    /// Health check endpoint
    /// </summary>
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow
        });
    }

    private List<string> CleanQuery(string query)
    {
        var stopwords = new HashSet<string> { "the", "a", "an", "and", "or", "but", "in", "on", "at", "to", "for", "of", "with", "by" };

        var words = Regex.Replace(query.ToLower(), @"[^\w\s]", " ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => !stopwords.Contains(w) && w.Length > 2)
            .ToList();

        return words;
    }
}

public class BookSearchRequest
{
    public string Query { get; set; } = string.Empty;
}

public class BookSearchResponse : List<BookCandidate>
{

}
