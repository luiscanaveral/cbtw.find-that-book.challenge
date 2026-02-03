using System.Text;
using SharpToken;

using FindThatBook.Models;

namespace FindThatBook.Utils;



public class PromptBuilder
{

    private static readonly GptEncoding _encoding =
        GptEncoding.GetEncoding("cl100k_base");
    public static string Build(string originalQuery, List<EnrichedCandidate> candidates)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"User Query: \"{originalQuery}\"");
        sb.AppendLine();
        sb.AppendLine("I've retrieved and enriched the following book candidates from Open Library:");
        sb.AppendLine();

        for (var i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            sb.AppendLine($"CANDIDATE {i + 1}:");
            sb.AppendLine($"  Work ID: {c.WorkId}");
            sb.AppendLine($"  Title: {c.Title} {string.Join(" ", c.TitleVariants)}");
            sb.AppendLine($"  Primary Author: {c.PrimaryAuthor}");

            if (c.Contributors.Any())
            {
                var otherContributors = c.Contributors.Where(a => a != c.PrimaryAuthor).ToList();
                if (otherContributors.Any())
                {
                    sb.AppendLine($"  Other Contributors: {string.Join(", ", otherContributors)}");
                }
            }

            if (c.FirstPublishYear.HasValue)
            {
                sb.AppendLine($"  First Published: {c.FirstPublishYear.Value}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("Analyze these candidates and rank the top 5 that best match the user's query.");
        sb.AppendLine();
        sb.AppendLine("Consider:");
        sb.AppendLine("- Exact vs partial title matches");
        sb.AppendLine("- Primary author vs contributors (illustrators, editors, etc.)");
        sb.AppendLine("- Special editions (illustrated, deluxe) if mentioned in query");
        sb.AppendLine("- Publication year if mentioned");
        sb.AppendLine("- Subject relevance");
        sb.AppendLine();
        sb.AppendLine("Return ONLY valid JSON (no markdown, no explanation) in this format:");
        sb.AppendLine("{");
        sb.AppendLine("  \"rankings\": [");
        sb.AppendLine("    {");
        sb.AppendLine("      \"workId\": \"/works/...\",");
        sb.AppendLine("      \"rank\": 1,");
        sb.AppendLine("      \"confidenceScore\": 95,");
        sb.AppendLine("      \"explanation\": \"Exact title match; Tolkien is primary author; has illustrated edition\",");
        sb.AppendLine("      \"matchingFactors\": [\"exact_title\", \"primary_author\", \"illustrated_edition\"]");
        sb.AppendLine("    }");
        sb.AppendLine("  ]");
        sb.AppendLine("}");

        var promptString =  sb.ToString();

        var tokenCount = _encoding.Encode(promptString).Count;
        Console.WriteLine($"Token count: {tokenCount}");
        return promptString;
    }
}
