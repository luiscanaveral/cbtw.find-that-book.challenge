using System.Text.RegularExpressions;

using FindThatBook.Models;

using SmartComponents.LocalEmbeddings;

namespace FindThatBook.Services;

public interface IEmbeddingsService
{
    List<BookCandidate> RankCandidates(string query, List<EnrichedCandidate> candidates);
}

public class EmbeddingsService : IEmbeddingsService
{
    private readonly LocalEmbedder _localEmbedder;
    private readonly ILogger<EmbeddingsService> _logger;

    public EmbeddingsService(LocalEmbedder localEmbedder, ILogger<EmbeddingsService> logger)
    {
        _localEmbedder = localEmbedder;
        _logger = logger;
    }

    public List<BookCandidate> RankCandidates(string query, List<EnrichedCandidate> candidates)
    {
        // Normalize query for string comparison
        var normalizedQuery = NormalizeString(query);

        // Generate embedding for the query
        // We use the raw query (cleaned but with spaces) for semantic embedding
        var queryEmbedding = _localEmbedder.Embed(query);

        var rankedWithScores = new List<(EnrichedCandidate Candidate, int RankTier, float Score, string Explanation)>();

        foreach (var candidate in candidates)
        {
            float similarity = 0;
            // Calculate embedding similarity for title
            if (!string.IsNullOrWhiteSpace(candidate.Title))
            {
                var titleEmbedding = _localEmbedder.Embed(candidate.Title);
                similarity = CosineSimilarity(queryEmbedding.Values.Span, titleEmbedding.Values.Span);
            }

            var normalizedTitle = NormalizeString(candidate.Title);
            var normalizedAuthor = NormalizeString(candidate.PrimaryAuthor);

            bool titleExactMatch = normalizedTitle.Equals(normalizedQuery, StringComparison.OrdinalIgnoreCase);
            bool authorMatch = normalizedAuthor.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase) ||
                               normalizedQuery.Contains(normalizedAuthor, StringComparison.OrdinalIgnoreCase); // naive author check

            // Check contributors
            bool contributorMatch = candidate.Contributors.Any(c => NormalizeString(c).Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase));

            // Ranking Logic
            if (titleExactMatch && authorMatch)
            {
                rankedWithScores.Add((candidate, 1, similarity, "Exact title and primary author match"));
            }
            else if (titleExactMatch && contributorMatch)
            {
                rankedWithScores.Add((candidate, 2, similarity, "Exact title and contributor match"));
            }
            else if (similarity > 0.65f && (authorMatch || contributorMatch)) // Threshold for 'Near match'
            {
                rankedWithScores.Add((candidate, 3, similarity, $"High semantic match ({similarity:F2}) and author/contributor match"));
            }
            else if (authorMatch)
            {
                rankedWithScores.Add((candidate, 4, similarity, "Author match fallback"));
            }
            else
            {
                rankedWithScores.Add((candidate, 5, similarity, $"Semantic match score: {similarity:F2}"));
            }
        }

        var results = rankedWithScores
            .OrderBy(x => x.RankTier)
            .ThenByDescending(x => x.Score)
            .Take(5)
            .Select(x => new BookCandidate
            {
                Title = x.Candidate.Title,
                Author = x.Candidate.PrimaryAuthor,
                FirstPublishYear = x.Candidate.FirstPublishYear,
                Explanation = x.Explanation,
                OpenLibraryId = x.Candidate.WorkId,
                CoverImageUrl = x.Candidate.CoverImageUrl
            })
            .ToList();

        _logger.LogInformation($"EmbeddingsService ranked {results.Count} results from {candidates.Count} candidates");

        return results;
    }

    private string NormalizeString(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        return Regex.Replace(text.ToLowerInvariant(), @"[^a-z0-9\s]", "").Trim();
    }

    private float CosineSimilarity(ReadOnlySpan<float> vecA, ReadOnlySpan<float> vecB)
    {
        var len = Math.Min(vecA.Length, vecB.Length);
        float dot = 0f;
        float magA = 0f;
        float magB = 0f;
        for (int i = 0; i < len; i++)
        {
            dot += vecA[i] * vecB[i];
            magA += vecA[i] * vecA[i];
            magB += vecB[i] * vecB[i];
        }
        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB) > 0 ? (float)(Math.Sqrt(magA) * Math.Sqrt(magB)) : 1f);
    }
}
