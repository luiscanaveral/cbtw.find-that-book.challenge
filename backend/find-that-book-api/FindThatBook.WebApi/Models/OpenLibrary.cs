using Newtonsoft.Json;

namespace FindThatBook.Models;

public class OpenLibrarySearchResponse
{
    public int NumFound { get; set; }
    public List<OpenLibraryDoc> Docs { get; set; } = new();
}

public class OpenLibraryDoc
{
    public string? Title { get; set; }
    [JsonProperty("subtitle")]
    public string? SubTitle { get; set; }
    [JsonProperty("author_name")]
    public List<string>? AuthorsNames { get; set; }

    [JsonProperty("author_key")]
    public List<string>? AuthorsKeys { get; set; }
    [JsonProperty("first_publish_year")]
    public int? FirstPublishYear { get; set; }
    public string? Key { get; set; }
    [JsonProperty("cover_i")]
    public int CoverImageId { get; set; }
}

public class OpenLibraryWork
{
    public string? Title { get; set; }
    public List<OpenLibraryAuthorRef>? Authors { get; set; }
    public string? Key { get; set; }
}

public class OpenLibraryAuthorRef
{
    public OpenLibraryAuthorInfo? Author { get; set; }
}

public class OpenLibraryAuthorInfo
{
    public string? Key { get; set; }
}

public class OpenLibraryAuthor
{
    public string? Name { get; set; }
    public string? Key { get; set; }
}

public class OpenLibraryEditionsResponse
{
    public List<OpenLibraryEdition> Entries { get; set; } = new();
}

public class OpenLibraryEdition
{
    public string? Title { get; set; }
    public List<string>? Publishers { get; set; }
    public string? Publish_date { get; set; }
}
