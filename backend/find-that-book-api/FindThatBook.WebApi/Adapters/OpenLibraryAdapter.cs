using FindThatBook.Models;

namespace FindThatBook.Adapters;

public class OpenLibraryAdapter
{
    public static EnrichedCandidate ToEnrichedCandidate(OpenLibraryDoc doc)
    {
        var enriched = new EnrichedCandidate
        {
            WorkId = doc.Key ?? "",
            Title = doc.Title ?? "Unknown",
            TitleVariants = new List<string> { doc.Title ?? "Unknown" },
            FirstPublishYear = doc.FirstPublishYear,
            Contributors = doc.AuthorsNames?.ToList() ?? new List<string>(),
            PrimaryAuthor = doc.AuthorsNames?.First() ?? "",
            CoverImageUrl = $"https://covers.openlibrary.org/b/id/{doc.CoverImageId}-L.jpg"
        };
        return enriched;
    }
    public static List<EnrichedCandidate> ToEnrichedCandidates(List<OpenLibraryDoc> docs)
    {
        return [.. docs.Select(d => OpenLibraryAdapter.ToEnrichedCandidate(d))];
    }
}
