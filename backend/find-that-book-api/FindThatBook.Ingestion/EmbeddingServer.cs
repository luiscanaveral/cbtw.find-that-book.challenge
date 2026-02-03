using System.Net.Http;
using System.Text;
using System.Text.Json;

public class EmbeddingClient
{
    private readonly HttpClient _http;

    public EmbeddingClient(string baseUrl)
    {
        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl)
        };
    }

    public async Task<float[]> EmbedAsync(string text)
    {
        var payload = new
        {
            texts = new[] { text }
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var resp = await _http.PostAsync("/embed", content);
        resp.EnsureSuccessStatusCode();

        var body = await resp.Content.ReadAsStringAsync();

        using var doc = JsonDocument.Parse(body);
        var vector = doc.RootElement
            .GetProperty("embeddings")[0]
            .EnumerateArray()
            .Select(x => x.GetSingle())
            .ToArray();

        return vector;
    }
}
