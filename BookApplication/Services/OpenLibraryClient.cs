using System.Text.Json;

namespace BookApplication.Services
{
    public record OpenLibraryBook(string Title, List<string> Authors, int? NumberOfPages);

    public interface IOpenLibraryClient
    {
        Task<OpenLibraryBook?> GetByIsbnAsync(string isbn, CancellationToken ct = default);
    }

    public class OpenLibraryClient : IOpenLibraryClient
    {
        private readonly HttpClient _http;
        private readonly ILogger<OpenLibraryClient> _log;
        public OpenLibraryClient(HttpClient http, ILogger<OpenLibraryClient> log)
        {
            _http = http; _log = log;
        }

        public async Task<OpenLibraryBook?> GetByIsbnAsync(string isbn, CancellationToken ct = default)
        {
            var url = $"https://openlibrary.org/isbn/{Uri.EscapeDataString(isbn)}.json";
            using var resp = await _http.GetAsync(url, ct);

            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            resp.EnsureSuccessStatusCode();

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var title = root.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";

            var authors = new List<string>();
            if (root.TryGetProperty("authors", out var authArr) && authArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in authArr.EnumerateArray())
                {
                    if (a.TryGetProperty("name", out var n) && n.GetString() is { Length: > 0 } name)
                        authors.Add(name);
                }
            }

            int? pages = null;
            if (root.TryGetProperty("number_of_pages", out var p) && p.TryGetInt32(out var pv))
                pages = pv;

            return new OpenLibraryBook(title, authors, pages);
        }
    }
}
