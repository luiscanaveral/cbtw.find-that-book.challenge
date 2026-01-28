

using System.Text.RegularExpressions;

using FindThatBook.Models;
using FindThatBook.Utils;

using Newtonsoft.Json;

namespace FindThatBook.Services;

public interface IOpenLibraryService
{
    Task<List<OpenLibraryDoc>> SearchBooksAsync(string query, int limit = 20);
    Task<OpenLibraryWork?> GetWorkDetailsAsync(string workId);
    Task<OpenLibraryAuthor?> GetAuthorDetailsAsync(string authorId);
    Task<List<OpenLibraryEdition>> GetWorkEditionsAsync(string workId, int limit = 5);
}

public class OpenLibraryService : IOpenLibraryService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenLibraryService> _logger;
    private const string BaseUrl = "https://openlibrary.org";

    private readonly RestApiCommunication _api;

    public OpenLibraryService(HttpClient httpClient, ILogger<OpenLibraryService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _api = new RestApiCommunication(BaseUrl);
    }

    public async Task<List<OpenLibraryDoc>> SearchBooksAsync(string query, int limit = 10)
    {
        var encodedQuery = Uri.EscapeDataString(query);
        var searchResponse = await _api.Get<OpenLibrarySearchResponse>($"/search.json?q={encodedQuery}&limit={limit}&fields=key,title,subtitle,author_name,author_key,first_publish_year,publisher,cover_i");
        _logger.LogInformation("Found {Count} results from Open Library", searchResponse.NumFound);
        return searchResponse?.Docs ?? new List<OpenLibraryDoc>();
    }

    public Task<OpenLibraryWork?> GetWorkDetailsAsync(string workId)
    {
        throw new NotImplementedException();
    }

    public Task<OpenLibraryAuthor?> GetAuthorDetailsAsync(string authorId)
    {
        throw new NotImplementedException();
    }

    public Task<List<OpenLibraryEdition>> GetWorkEditionsAsync(string workId, int limit = 5)
    {
        throw new NotImplementedException();
    }
}
