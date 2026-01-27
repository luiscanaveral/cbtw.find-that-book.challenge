
using System.Collections.Generic;
using System.Threading.Tasks;

using FindThatBook.Controllers;
using FindThatBook.Models;
using FindThatBook.Services;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

using Moq;

using Xunit;

namespace FindThatBook.Tests.Controllers
{
    public class BookControllerTests
    {
        private readonly Mock<ILogger<BookController>> _mockLogger;
        private readonly Mock<IOpenLibraryService> _mockOpenLibraryService;
        private readonly Mock<IGeminiService> _mockGeminiService;
        private readonly Mock<IDeepSeekService> _mockDeepSeekService;
        private readonly Mock<IOpenIAService> _mockOpenIAService;
        private readonly BookController _controller;

        public BookControllerTests()
        {
            _mockLogger = new Mock<ILogger<BookController>>();
            _mockOpenLibraryService = new Mock<IOpenLibraryService>();
            _mockGeminiService = new Mock<IGeminiService>();
            _mockDeepSeekService = new Mock<IDeepSeekService>();
            _mockOpenIAService = new Mock<IOpenIAService>();

            _controller = new BookController(
                _mockLogger.Object,
                _mockOpenLibraryService.Object,
                _mockGeminiService.Object,
                _mockDeepSeekService.Object,
                _mockOpenIAService.Object
            );
        }

        [Fact]
        public async Task Search_ReturnsOkWithResults_WhenServiceReturnsDocs()
        {
            // Arrange
            var request = new BookSearchRequest { Query = "test query" };
            var openLibraryDocs = new List<OpenLibraryDoc>
            {
                new OpenLibraryDoc
                {
                    Key = "/works/OL123W",
                    Title = "Test Book",
                    AuthorsNames = new List<string>(){"Test Author" },
                    FirstPublishYear = 2023,
                    CoverImageId = 123
                }
            };

            _mockOpenLibraryService
                .Setup(s => s.SearchBooksAsync(It.IsAny<string>(), It.IsAny<int>()))
                .ReturnsAsync(openLibraryDocs);

            var aiRankingResponse = new AiRankingResponse
            {
                Rankings = new List<RankedBook>
                {
                    new RankedBook
                    {
                        WorkId = "/works/OL123W",
                        Rank = 1,
                        Explanation = "Good match"
                    }
                }
            };

            _mockOpenIAService
                .Setup(s => s.AskRankCandidates(It.IsAny<string>()))
                .ReturnsAsync(aiRankingResponse);

            // Act
            var result = await _controller.Search(request);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedCandidates = Assert.IsType<List<BookCandidate>>(okResult.Value);

            Assert.Single(returnedCandidates);
            Assert.Equal("Test Book", returnedCandidates[0].Title);
            Assert.Equal("Test Author", returnedCandidates[0].Author);
        }

        [Fact]
        public async Task Search_ReturnsOkWithEmptyList_WhenServiceReturnsNoDocs()
        {
            // Arrange
            var request = new BookSearchRequest { Query = "unknown book" };
            _mockOpenLibraryService
                .Setup(s => s.SearchBooksAsync(It.IsAny<string>(), It.IsAny<int>()))
                .ReturnsAsync(new List<OpenLibraryDoc>());

            var aiRankingResponse = new AiRankingResponse { Rankings = new List<RankedBook>() };
            _mockOpenIAService
                 .Setup(s => s.AskRankCandidates(It.IsAny<string>()))
                 .ReturnsAsync(aiRankingResponse);

            // Act
            var result = await _controller.Search(request);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var returnedCandidates = Assert.IsType<List<BookCandidate>>(okResult.Value);

            Assert.Empty(returnedCandidates);
        }
    }
}
