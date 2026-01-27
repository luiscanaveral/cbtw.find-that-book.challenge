

namespace FindThatBook.Models;


public class EnrichedCandidate
{
    public string WorkId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<string> TitleVariants { get; set; } = new();
    public string PrimaryAuthor { get; set; } = string.Empty;
    public List<string> Contributors { get; set; } = new();
    public int? FirstPublishYear { get; set; }
    //public List<string> Publishers { get; set; } = new();
    //public List<string> Subjects { get; set; } = new();
    //public List<EditionInfo> NotableEditions { get; set; } = new();
    public string? CoverImageUrl { get; set; }
}

public class EditionInfo
{
    public string? Title { get; set; }
    public string? Publisher { get; set; }
    public string? PublishDate { get; set; }
    public bool IsIllustrated { get; set; }
    public bool IsDeluxe { get; set; }
}

public class AiRankingResponse
{
    public List<RankedBook> Rankings { get; set; } = new();
}

public class RankedBook
{
    public string WorkId { get; set; } = string.Empty;
    public int Rank { get; set; }
    public int ConfidenceScore { get; set; } // 0-100
    public string Explanation { get; set; } = string.Empty;
    public List<string> MatchingFactors { get; set; } = new();
}

public class BookCandidate
{
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public int? FirstPublishYear { get; set; }
    public string Explanation { get; set; } = string.Empty;
    public string? OpenLibraryId { get; set; }
    public string? CoverImageUrl { get; set; }
}
