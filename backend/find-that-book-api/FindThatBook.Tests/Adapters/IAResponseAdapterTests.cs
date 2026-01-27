
using System.Collections.Generic;
using System.Linq;

using FindThatBook.Adapters;
using FindThatBook.Models;

using Xunit;

namespace FindThatBook.Tests.Adapters
{
    public class IAResponseAdapterTests
    {
        [Fact]
        public void MapRankingsToResults_MapsAndSortsCorrectly()
        {
            // Arrange
            var rankings = new AiRankingResponse
            {
                Rankings = new List<RankedBook>
                {
                    new RankedBook { WorkId = "/works/2", Rank = 2, Explanation = "Second best" },
                    new RankedBook { WorkId = "/works/1", Rank = 1, Explanation = "Best match" },
                    new RankedBook { WorkId = "/works/3", Rank = 3, Explanation = "Third match" }
                }
            };

            var enrichedCandidates = new List<EnrichedCandidate>
            {
                new EnrichedCandidate
                {
                    WorkId = "/works/1",
                    Title = "Book One",
                    PrimaryAuthor = "Author A",
                    FirstPublishYear = 2020,
                    CoverImageUrl = "url1"
                },
                new EnrichedCandidate
                {
                    WorkId = "/works/2",
                    Title = "Book Two",
                    PrimaryAuthor = "Author B",
                    FirstPublishYear = 2021,
                    CoverImageUrl = "url2"
                },
                new EnrichedCandidate
                {
                    WorkId = "/works/3",
                    Title = "Book Three",
                    PrimaryAuthor = "Author C",
                    FirstPublishYear = 2022,
                    CoverImageUrl = "url3"
                }
            };

            // Act
            var results = IAResponseAdapter.MapRankingsToResults(rankings, enrichedCandidates);

            // Assert
            Assert.Equal(3, results.Count);

            // Verify order (Rank 1 -> Rank 2 -> Rank 3)
            Assert.Equal("Book One", results[0].Title);
            Assert.Equal("Best match", results[0].Explanation);

            Assert.Equal("Book Two", results[1].Title);
            Assert.Equal("Second best", results[1].Explanation);

            Assert.Equal("Book Three", results[2].Title);
            Assert.Equal("Third match", results[2].Explanation);
        }

        [Fact]
        public void MapRankingsToResults_IgnoresRankingsWithoutMatchingCandidate()
        {
            // Arrange
            var rankings = new AiRankingResponse
            {
                Rankings = new List<RankedBook>
                {
                    new RankedBook { WorkId = "/works/1", Rank = 1, Explanation = "Match" },
                    new RankedBook { WorkId = "/works/missing", Rank = 2, Explanation = "No match" }
                }
            };

            var enrichedCandidates = new List<EnrichedCandidate>
            {
                new EnrichedCandidate { WorkId = "/works/1", Title = "Book One" }
            };

            // Act
            var results = IAResponseAdapter.MapRankingsToResults(rankings, enrichedCandidates);

            // Assert
            Assert.Single(results);
            Assert.Equal("Book One", results[0].Title);
        }

        [Fact]
        public void MapRankingsToResults_IgnoresCandidatesWithoutRanking()
        {
            // Arrange
            var rankings = new AiRankingResponse
            {
                Rankings = new List<RankedBook>
                {
                    new RankedBook { WorkId = "/works/1", Rank = 1, Explanation = "Match" }
                }
            };

            var enrichedCandidates = new List<EnrichedCandidate>
            {
                new EnrichedCandidate { WorkId = "/works/1", Title = "Book One" },
                new EnrichedCandidate { WorkId = "/works/ignored", Title = "Book Ignored" }
            };

            // Act
            var results = IAResponseAdapter.MapRankingsToResults(rankings, enrichedCandidates);

            // Assert
            Assert.Single(results);
            Assert.Equal("Book One", results[0].Title);
        }
    }
}
