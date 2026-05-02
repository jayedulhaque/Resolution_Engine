using System.Net.Http.Headers;
using System.Text.Json;
using DotNetClient.Models;

namespace DotNetClient.Services;

public sealed class AIEngineService(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<AnalyzePoeResponse> AnalyzeImageAsync(Stream imageStream, string fileName)
    {
        using var content = new MultipartFormDataContent();
        using var imageContent = new StreamContent(imageStream);
        imageContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(imageContent, "file", fileName);

        using var response = await httpClient.PostAsync("/analyze-poe", content);
        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"AI Engine returned {(int)response.StatusCode}: {responseBody}"
            );
        }

        var result = JsonSerializer.Deserialize<AnalyzePoeResponse>(responseBody, JsonOptions);
        if (result is null)
        {
            throw new InvalidOperationException("AI Engine returned an empty payload.");
        }

        return result;
    }
}
