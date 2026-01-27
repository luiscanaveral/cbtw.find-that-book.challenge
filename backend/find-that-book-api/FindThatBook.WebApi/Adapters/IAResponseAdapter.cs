using FindThatBook.Models;

namespace FindThatBook.Adapters;



public class IAResponseAdapter
{
    public static List<BookCandidate> MapRankingsToResults(AiRankingResponse rankings, List<EnrichedCandidate> enrichedCandidates)
    {
        var results = new List<BookCandidate>();

        foreach (var ranking in rankings.Rankings.OrderBy(r => r.Rank))
        {
            var enriched = enrichedCandidates.FirstOrDefault(c => c.WorkId == ranking.WorkId);
            if (enriched != null)
            {
                results.Add(new BookCandidate
                {
                    Title = enriched.Title,
                    Author = enriched.PrimaryAuthor,
                    FirstPublishYear = enriched.FirstPublishYear,
                    Explanation = ranking.Explanation,
                    OpenLibraryId = enriched.WorkId,
                    CoverImageUrl = enriched.CoverImageUrl
                });
            }
        }
        return results;
    }
}

