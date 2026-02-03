using System.Collections.Generic;

using Microsoft.Extensions.Logging;

using Xunit;

namespace FindThatBook.Tests.Ingestion;

public class UtilTests
{

    public static IEnumerable<object[]> GetProblematicData()
    {
        yield return new object[]
        {
            "/works/OL42366050W",
            "{\"type\": {\"key\": \"/type/work\"}, \"title\": \"Mi-pi \\u02bbolelim\", \"subjects\": [\"Mahzorim\", \"Texts\", \"Rosh ha-Shanah\", \"Liturgy\", \"Judaism\"], \"key\": \"/works/OL42366050W\", \"latest_revision\": 1, \"revision\": 1, \"created\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-18T03:29:43.915612\"}, \"last_modified\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-18T03:29:43.915612\"}}"
        };
        yield return new object[]
        {
            "/works/OL42371139W",
            "{\"type\": {\"key\": \"/type/work\"}, \"title\": \"Press references\", \"subject_people\": [\"C. L. F. Borckenhagen (-1898)\"], \"key\": \"/works/OL42371139W\", \"latest_revision\": 1, \"revision\": 1, \"created\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-19T08:03:02.581369\"}, \"last_modified\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-19T08:03:02.581369\"}}"
        };
        yield return new object[]
        {
            "/works/OL42373197W",
            "{\"type\": {\"key\": \"/type/work\"}, \"title\": \"\\u6613\\u53bf\\u571f\\u5730\\u5fd7\", \"key\": \"/works/OL42373197W\", \"latest_revision\": 1, \"revision\": 1, \"created\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-19T20:38:47.029865\"}, \"last_modified\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-19T20:38:47.029865\"}}"
        };
        yield return new object[]
        {
            "/works/OL42381150W",
            "{\"type\": {\"key\": \"/type/work\"}, \"title\": \"Stosunki kraj\\u00f3w socjalistycznych z Republika\\u031c Federalna\\u031c Niemiec\", \"key\": \"/works/OL42381150W\", \"latest_revision\": 1, \"revision\": 1, \"created\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-21T21:49:05.477640\"}, \"last_modified\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-21T21:49:05.477640\"}}"
        };
        yield return new object[]
        {
            "/works/OL42384365W",
            "{\"type\": {\"key\": \"/type/work\"}, \"title\": \"Antwort auff ein Send-Schreiben eines F\\u00fcrnehmen vom Adels\", \"subjects\": [\"Church history\", \"Religion and politics\", \"Tracts\"], \"subject_places\": [\"Augsburg (Germany)\", \"Germany\"], \"subject_times\": [\"17th century\"], \"key\": \"/works/OL42384365W\", \"latest_revision\": 1, \"revision\": 1, \"created\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-23T03:19:17.618579\"}, \"last_modified\": {\"type\": \"/type/datetime\", \"value\": \"2025-01-23T03:19:17.618579\"}}"
        };
    }

    [Theory]
    [MemberData(nameof(GetProblematicData))]
    public void ExtractWork_ReturnsNull_WhenAuthorsAreMissing(string sourceKey, string json)
    {
        // Arrange
        // The user logs show "Error Parsing" which we know comes from Program.cs when book is null.
        // This confirms line 111-112 of Util.cs: keys with no authors return null.
        var authorMap = new Dictionary<string, string>();

        // Act
        var result = global::Util.ExtractWork(sourceKey, json, authorMap);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void ExtractWork_ReturnsBook_WhenAuthorsArePresent()
    {
        // Arrange
        var sourceKey = "/works/OL12345W";
        var authorKey = "/authors/OL6789A";
        var authorName = "Jane Doe";
        var authorMap = new Dictionary<string, string>
        {
            { authorKey, authorName }
        };

        var json = $@"{{
            ""type"": {{""key"": ""/type/work""}},
            ""title"": ""Valid Book Title"",
            ""description"": ""Valid Description"",
            ""authors"": [
                {{
                    ""author"": {{ ""key"": ""{authorKey}"" }},
                    ""type"": {{ ""key"": ""/type/author_role"" }}
                }}
            ],
            ""key"": ""{sourceKey}""
        }}";

        // Act
        var result = global::Util.ExtractWork(sourceKey, json, authorMap);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(sourceKey, result.Key);
        Assert.Equal("Valid Book Title", result.Title);
        Assert.Single(result.Authors);
        Assert.Equal(authorName, result.Authors[0]);
    }

    [Fact]
    public void ExtractWork_ReturnsNull_WhenAuthorKeyNotInMap()
    {
        // Arrange
        var sourceKey = "/works/OL12345W";
        var authorKey = "/authors/OL6789A";
        // Map is empty, so authorKey won't be found
        var authorMap = new Dictionary<string, string>();

        var json = $@"{{
            ""type"": {{""key"": ""/type/work""}},
            ""title"": ""Valid Book Title"",
            ""authors"": [
                {{
                    ""author"": {{ ""key"": ""{authorKey}"" }}
                }}
            ]
        }}";

        // Act
        var result = global::Util.ExtractWork(sourceKey, json, authorMap);

        // Assert
        // Code line 111: if authors.Count == 0 return null
        // Code line 103: checks authorMap.TryGetValue
        // Since map is empty, no author added. Count == 0. Returns null.
        Assert.Null(result);
    }
}
