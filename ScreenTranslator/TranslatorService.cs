using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ScreenTranslator;

public sealed class TranslatorService
{
    private readonly HttpClient _httpClient = new();
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);

    public async Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> texts, AppSettings settings, CancellationToken cancellationToken)
    {
        if (texts.Count == 0)
            return Array.Empty<string>();

        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            throw new InvalidOperationException("API key is empty. Open settings and add an OpenAI-compatible API key.");

        var result = new string[texts.Count];
        var pending = new List<string>();

        for (var i = 0; i < texts.Count; i++)
        {
            if (_cache.TryGetValue(texts[i], out var cached))
                result[i] = cached;
            else if (!pending.Contains(texts[i], StringComparer.Ordinal))
                pending.Add(texts[i]);
        }

        if (pending.Count > 0)
        {
            var translated = await TranslatePendingAsync(pending, settings, cancellationToken);
            for (var i = 0; i < pending.Count && i < translated.Count; i++)
                _cache[pending[i]] = translated[i];

            TrimCache();
        }

        for (var i = 0; i < texts.Count; i++)
            result[i] = _cache.TryGetValue(texts[i], out var translated) ? translated : texts[i];

        return result;
    }

    private async Task<IReadOnlyList<string>> TranslatePendingAsync(IReadOnlyList<string> texts, AppSettings settings, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.ApiEndpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);

        var systemPrompt = $"{settings.Prompt}\nTarget language: {settings.TargetLanguage}.";
        var payload = new
        {
            model = settings.Model,
            temperature = settings.Temperature,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = JsonSerializer.Serialize(texts) }
            }
        };

        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Translation API error {(int)response.StatusCode}: {body}");

        var content = JsonNode.Parse(body)?["choices"]?[0]?["message"]?["content"]?.GetValue<string>() ?? "";
        return ParseTranslations(content, texts);
    }

    private static IReadOnlyList<string> ParseTranslations(string content, IReadOnlyList<string> fallback)
    {
        var trimmed = content.Trim();
        var start = trimmed.IndexOf('[');
        var end = trimmed.LastIndexOf(']');
        if (start >= 0 && end > start)
            trimmed = trimmed[start..(end + 1)];

        try
        {
            var parsed = JsonSerializer.Deserialize<List<string>>(trimmed);
            if (parsed is not null && parsed.Count == fallback.Count)
                return parsed;
        }
        catch
        {
        }

        var lines = content
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Trim('-', ' ', '"'))
            .ToList();

        return lines.Count == fallback.Count ? lines : fallback;
    }

    private void TrimCache()
    {
        if (_cache.Count <= 2000)
            return;

        foreach (var key in _cache.Keys.Take(_cache.Count - 1500).ToList())
            _cache.Remove(key);
    }
}
