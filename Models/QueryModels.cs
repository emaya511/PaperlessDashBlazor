using PaperlessDashBlazor.Data;
using PaperlessDashBlazor.Services;

namespace PaperlessDashBlazor.Models;
public enum QueryType
{
    Tag,
    Title,
    ArchiveNumber,
    AddedDate,
    Id
}

public class PaperlessQuery
{
    private readonly PaperlessService _paperless;

    public QueryType Type { get; set; } = QueryType.Tag;

    /// <summary>Selected tag when Type == QueryType.Tag</summary>
    public TagEntity? TagSelected { get; set; }

    /// <summary>Search text when Type == QueryType.FullText</summary>
    public string? SearchText { get; set; }

    public int PageSize { get; set; } = 10;

    // ── Execution State ───────────────────────────────────────────────────
    public bool IsLoading { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? LastRefreshed { get; set; }

    // ── Results ───────────────────────────────────────────────────────────
    public List<DocEntity> Documents { get; set; } = [];
    public int TotalCount { get; set; }

    // ── Selected Document & Preview Details ──────────────────────────────
    public DocEntity? DocSelected { get; set; }
    public string? SelectedDocThumbnail { get; set; }

    /// <summary>Event raised whenever state changes (results loaded, selection changed)</summary>
    public event Action? OnChange;
    public void NotifyChanged() => OnChange?.Invoke();
    public QueryEntity Query {get; set;}
    public PaperlessQuery(PaperlessService paperless)
    {
        _paperless = paperless;
        Query = new QueryEntity();
    }
    public PaperlessQuery(QueryEntity qryEnty, PaperlessService paperless)
    {
        _paperless = paperless;
        Query = qryEnty;
        Type = qryEnty.Type;
        SearchText = qryEnty.SearchText;
        if (qryEnty.TagId.HasValue)
        {
            TagSelected = new TagEntity
            {
                PaperlessId = qryEnty.TagId.Value,
                Name = qryEnty.TagName ?? string.Empty
            };
        }
    }

    /// <summary>Converts this query model into a QueryEntity for DB persistence.</summary>
    public QueryEntity ToEntity() => new()
    {
        Type = Type,
        TagId = TagSelected?.PaperlessId,
        TagName = TagSelected?.Name,
        SearchText = SearchText
    };

    /// <summary>Builds the Paperless-NGX query parameter fragment (e.g. "tags__id__all=5&amp;").</summary>
    public string ToQueryParam() => Type switch
    {
        QueryType.Tag when TagSelected is not null => $"tags__id__all={TagSelected.PaperlessId}&",
        QueryType.Title when !string.IsNullOrWhiteSpace(SearchText) => $"title__icontains={Uri.EscapeDataString(SearchText.Trim())}&",
        QueryType.ArchiveNumber when !string.IsNullOrWhiteSpace(SearchText) => $"archive_serial_number={Uri.EscapeDataString(SearchText.Trim())}&",
        QueryType.AddedDate when !string.IsNullOrWhiteSpace(SearchText) => $"added__date={Uri.EscapeDataString(SearchText.Trim())}&",
        QueryType.Id when !string.IsNullOrWhiteSpace(SearchText) => $"id={Uri.EscapeDataString(SearchText.Trim())}&",
        _ => string.Empty
    };
}
