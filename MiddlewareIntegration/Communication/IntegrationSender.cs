using System.Net.Http;
using System.Text.Json;

namespace MiddlewareIntegration.Communication;

public class IntegrationSender
{
    private readonly HttpClient _httpClient;

    public IntegrationSender(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<HttpResponseMessage> SendHl7Async(
        string url,
        string hl7Message)
    {
        var content = new StringContent(
            hl7Message,
            System.Text.Encoding.UTF8,
            "text/plain");

        return await _httpClient.PostAsync(url, content);
    }

    public async Task<HttpResponseMessage> SendJsonAsync(
        string url,
        JsonElement json)
    {
        return await _httpClient.PostAsJsonAsync(url, json);
    }
}