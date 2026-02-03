using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using FindThatBook.Domain.Models;

using Nest;

namespace FindThatBook.Services;

public partial class MarkovChainService : IMarkovChainService
{
    private readonly IElasticClient _client;
    private readonly Random _random = new Random();

    public MarkovChainService(IElasticClient client)
    {
        _client = client;
    }

    public async Task<List<string>> GetNextWordAsync(string currentWord)
    {
        if (string.IsNullOrWhiteSpace(currentWord))
        {
            return new List<string>();
        }

        var response = await _client.SearchAsync<SearchDocument>(s => s
            .Query(q => q
                .MatchPhrasePrefix(m => m
                    .Field(f => f.Text)
                    .Query(currentWord)
                )
            )
            .Size(1000) // Increased limit to gather more data for predictions
        );

        if (!response.IsValid || response.Documents.Count == 0)
        {
            return new List<string>();
        }

        var nextWords = new List<string>();

        foreach (var doc in response.Documents)
        {
            if (string.IsNullOrEmpty(doc.Text)) continue;

            // Simple tokenization to match the previous logic
            var words = NonWordOrWhitespaceRegex().Replace(doc.Text, "")
                .Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < words.Length - 1; i++)
            {
                // Use StartsWith for partial matching support
                if (words[i].StartsWith(currentWord, StringComparison.OrdinalIgnoreCase))
                {
                    nextWords.Add(words[i + 1]);
                }
            }
        }

        return nextWords.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }


    [GeneratedRegex(@"[^\w\s]")]
    private static partial Regex NonWordOrWhitespaceRegex();
}
