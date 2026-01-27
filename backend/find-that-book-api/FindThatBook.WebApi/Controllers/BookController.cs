

using FindThatBook.Adapters;
using FindThatBook.Models;
using FindThatBook.Services;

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

    private readonly IGeminiService _geminiService;

    private readonly IDeepSeekService _deepSeekService;
    private readonly IOpenIAService _openIAService;

    public BookController(ILogger<BookController> logger,
        IOpenLibraryService openLibraryService,
        IGeminiService geminiService,
        IDeepSeekService deepSeekService,
        IOpenIAService openIAService
        )
    {
        _logger = logger;
        _openLibraryService = openLibraryService;
        _geminiService = geminiService;
        _deepSeekService = deepSeekService;
        _openIAService = openIAService;
    }


    /// <summary>
    /// Search for books using RAG (Retrieval Augmented Generation)
    /// </summary>
    /// <param name="request">The search request containing the query text</param>
    /// <returns>A list of up to 5 book candidates ranked by AI with explanations</returns>
    [HttpPost("search")]
    //[ProducesResponseType(typeof(List<BookCandidate>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<BookSearchResponse>> Search([FromBody] BookSearchRequest request)
    {


        var query = string.Join(", ", CleanQuery(request.Query));
        var docs = await _openLibraryService.SearchBooksAsync(query);

        var candidates = OpenLibraryAdapter.ToEnrichedCandidates(docs);

        var prompt = PromptBuilder.Build(query, candidates);

        Console.WriteLine(prompt);


        //var ia_results = await _geminiService.AskRankCandidates(prompt);
        //await _deepSeekService.AskRankCandidates(prompt);
        var iaRankingResult = await _openIAService.AskRankCandidates(prompt);

        var results = IAResponseAdapter.MapRankingsToResults(iaRankingResult, candidates);
        _logger.LogInformation($"After ranking results, we filter {results.Count}/{docs.Count()}");


        return Ok(results);
        //return Ok(new BookSearchResponse());
    }

    /*[HttpGet("results_rating_test")]
    public IActionResult ResultsRatingTest()
    {
        
    }*/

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
