namespace FindThatBook.Utils;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

using Newtonsoft.Json;


public class RestApiCommunication
{
    private readonly HttpClient _httpClient;
    public RestApiCommunication(string baseAddress)
    {
        _httpClient = new HttpClient();
        if (!string.IsNullOrEmpty(baseAddress))
        {
            _httpClient.BaseAddress = new Uri(baseAddress);
        }
        _httpClient.Timeout = TimeSpan.FromSeconds(10);
        _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
    }

    // Generic GET method to fetch data and deserialize it
    public async Task<T> Get<T>(string url)
    {
        HttpResponseMessage response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode(); // Throws an exception for 4xx or 5xx responses

        var responseBody = await response.Content.ReadAsStringAsync();
        var result = JsonConvert.DeserializeObject<T>(responseBody);
        return result ?? throw new InvalidOperationException("API returned null or invalid JSON.");
    }

    // Generic POST method to send data and receive a deserialized response
    public async Task<TResponse> Post<TRequest, TResponse>(string url, TRequest data)
    {
        var jsonContent = JsonConvert.SerializeObject(data);
        var contentString = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        HttpResponseMessage response = await _httpClient.PostAsync(url, contentString);
        response.EnsureSuccessStatusCode();

        var responseBody = await response.Content.ReadAsStringAsync();
        var result =  JsonConvert.DeserializeObject<TResponse>(responseBody);
        return result ?? throw new InvalidOperationException("API returned null or invalid JSON.");
    }

    // Example of a simpler POST method if you don't need a specific return type
    public async Task Post(string url, object data)
    {
        var jsonContent = JsonConvert.SerializeObject(data);
        var contentString = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        HttpResponseMessage response = await _httpClient.PostAsync(url, contentString);
        response.EnsureSuccessStatusCode();
    }

    // You can add similar methods for Put, Delete, Patch, etc.
}
