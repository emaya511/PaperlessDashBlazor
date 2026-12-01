using System.Text.Json;
using PaperlessDashBlazor.Data;
using PaperlessDashBlazor.Models;

namespace PaperlessDashBlazor.Services;

public class PaperlessService
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    public PaperlessService(IHttpClientFactory factory)
    {
        _http = factory.CreateClient("paperless");
    }

    // ── Tags ──────────────────────────────────────────────────────────────

    /// <summary>Returns all tags, ordered by name.</summary>
    public async Task<List<TagEntity>> GetTagsAsync()
    {
        try
        {
            var response = await _http.GetStringAsync("api/tags/?page_size=200&ordering=name");
            var page = JsonSerializer.Deserialize<PaperlessPage<PaperlessTag>>(response, _json);
            return page?.Results.Select(t => new TagEntity
            {
                PaperlessId = t.Id,
                Name = t.Name,
                Colour = t.Colour,
                DocumentCount = t.DocumentCount
            }).ToList() ?? [];
        }
        catch
        {
            return [];
        }
    }

    // ── Documents ─────────────────────────────────────────────────────────

    /// <summary>Returns up to <paramref name="limit"/> documents matching a raw query string (e.g. "tags__id__all=5&amp;").</summary>
    public async Task<(List<DocEntity> Documents, int TotalCount)> GetDocumentsAsync(
        string queryString, int limit = 10)
    {
        try
        {
            var url = $"api/documents/?{queryString}page_size={limit}&ordering=-created";
            var response = await _http.GetStringAsync(url);
            var page = JsonSerializer.Deserialize<PaperlessPage<PaperlessDocument>>(response, _json);
            var docs = page?.Results.Select(d => new DocEntity
            {
                PaperlessId = d.Id,
                Title = d.Title,
                Created = d.Created,
                Correspondent = d.Correspondent,
                Tags = d.Tags.Select(tid => new TagEntity { PaperlessId = tid }).ToList()
            }).ToList() ?? [];
            return (docs, page?.Count ?? 0);
        }
        catch
        {
            return ([], 0);
        }
    }

    /// <summary>Returns up to <paramref name="limit"/> documents that have the given tag.</summary>
    public async Task<(List<DocEntity> Documents, int TotalCount)> GetDocumentsByTagAsync(
        int tagId, int limit = 10)
        => await GetDocumentsAsync($"tags__id__all={tagId}&", limit);

    /// <summary>Returns the URL to open a document directly in Paperless-NGX.</summary>
    public string GetDocumentUrl(int documentId) =>
        $"{_http.BaseAddress}documents/{documentId}/details/";

    // ── Thumbnails ────────────────────────────────────────────────────────

    /// <summary>
    /// Fetches the thumbnail image for a document and returns it as a
    /// base64 data URI ready for &lt;img src&gt;.  Returns null on failure.
    /// </summary>
    public async Task<string?> GetDocumentThumbnailAsync(int documentId)
    {
        try
        {
            var bytes = await _http.GetByteArrayAsync($"api/documents/{documentId}/thumb/");
            return $"data:image/jpeg;base64,{Convert.ToBase64String(bytes)}";
        }
        catch
        {
            return null;
        }
    }
}
