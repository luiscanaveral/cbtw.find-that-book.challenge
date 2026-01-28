
using System.Collections.Generic;
using System.Linq;

using FindThatBook.Adapters;
using FindThatBook.Models;

using Xunit;

namespace FindThatBook.Tests.Adapters
{
    public class OpenLibraryAdapterTests
    {
        [Fact]
        public void ToEnrichedCandidate_MapsCorrectly_WhenAllFieldsPresent()
        {
            // Arrange
            var doc = new OpenLibraryDoc
            {
                Key = "/works/OL123W",
                Title = "Test Book",
                SubTitle = "subtitle",
                AuthorsNames = ["Author One", "Author Two"],
                FirstPublishYear = 2023,
                CoverImageId = 12345
            };

            // Act
            var result = OpenLibraryAdapter.ToEnrichedCandidate(doc);

            // Assert
            Assert.Equal("/works/OL123W", result.WorkId);
            Assert.Equal("Test Book", result.Title);
            Assert.Single(result.TitleVariants);
            Assert.Contains("subtitle", result.TitleVariants);
            Assert.Equal(2023, result.FirstPublishYear);
            Assert.Equal(2, result.Contributors.Count);
            Assert.Equal("Author One", result.PrimaryAuthor);
            Assert.Equal("https://covers.openlibrary.org/b/id/12345-L.jpg", result.CoverImageUrl);
        }

        [Fact]
        public void ToEnrichedCandidate_HandlesNullValues_Correctly()
        {
            // Arrange
            var doc = new OpenLibraryDoc
            {
                Key = null,
                Title = null,
                SubTitle ="Unknown",
                AuthorsNames = null,
                FirstPublishYear = 0,
                CoverImageId = 0
            };

            // Act
            var result = OpenLibraryAdapter.ToEnrichedCandidate(doc);

            // Assert
            Assert.Equal("", result.WorkId);
            Assert.Equal("Unknown", result.Title);
            Assert.Single(result.TitleVariants);
            Assert.Contains("Unknown", result.TitleVariants);
            Assert.Equal(0, result.FirstPublishYear);
            Assert.Empty(result.Contributors);
            Assert.Equal("", result.PrimaryAuthor);
            Assert.Equal("https://covers.openlibrary.org/b/id/0-L.jpg", result.CoverImageUrl);
        }

        [Fact]
        public void ToEnrichedCandidates_MapsListCorrectly()
        {
            // Arrange
            var docs = new List<OpenLibraryDoc>
            {
                new OpenLibraryDoc { Key = "/works/1", Title = "Book 1" },
                new OpenLibraryDoc { Key = "/works/2", Title = "Book 2" }
            };

            // Act
            var results = OpenLibraryAdapter.ToEnrichedCandidates(docs);

            // Assert
            Assert.Equal(2, results.Count);
            Assert.Equal("/works/1", results[0].WorkId);
            Assert.Equal("Book 1", results[0].Title);
            Assert.Equal("/works/2", results[1].WorkId);
            Assert.Equal("Book 2", results[1].Title);
        }
    }
}
