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
    public QueryType Type { get; set; } = QueryType.Tag;

    /// <summary>Selected tag when Type == QueryType.Tag</summary>
    public PaperlessTag? TagSelected { get; set; }

    /// <summary>Search text when Type == QueryType.Title / ArchiveNumber / AddedDate / Id</summary>
    public string? SearchText { get; set; }

    public PaperlessQuery(PaperlessService _) { }

    public PaperlessQuery(QueryEntity qryEnty, PaperlessService _)
    {
        Type = qryEnty.Type;
        SearchText = qryEnty.SearchText;
        if (qryEnty.TagId.HasValue)
        {
            TagSelected = new PaperlessTag
            {
                Id = qryEnty.TagId.Value,
                Name = qryEnty.TagName ?? string.Empty
            };
        }
    }

    /// <summary>Converts this query model into a QueryEntity for DB persistence.</summary>
    public QueryEntity ToEntity() => new()
    {
        Type = Type,
        TagId = TagSelected?.Id,
        TagName = TagSelected?.Name,
        SearchText = SearchText
    };

    /// <summary>Builds the Paperless-NGX query parameter fragment (e.g. "tags__id__all=5&amp;").</summary>
    public string ToQueryParam() => Type switch
    {
        QueryType.Tag when TagSelected is not null => $"tags__id__all={TagSelected.Id}&",
        QueryType.Title when !string.IsNullOrWhiteSpace(SearchText) => $"title__icontains={Uri.EscapeDataString(SearchText.Trim())}&",
        QueryType.ArchiveNumber when !string.IsNullOrWhiteSpace(SearchText) => $"archive_serial_number={Uri.EscapeDataString(SearchText.Trim())}&",
        QueryType.AddedDate when !string.IsNullOrWhiteSpace(SearchText) => $"added__date={Uri.EscapeDataString(SearchText.Trim())}&",
        QueryType.Id when !string.IsNullOrWhiteSpace(SearchText) => $"id={Uri.EscapeDataString(SearchText.Trim())}&",
        _ => string.Empty
    };

    /// <summary>Combines multiple queries into a single Paperless-NGX query string, merging Tag queries into tags__id__all=1,2&amp;.</summary>
    public static string BuildCombinedQueryString(IEnumerable<PaperlessQuery> queries)
    {
        var list = queries.ToList();
        var tagIds = list
            .Where(q => q.Type == QueryType.Tag && q.TagSelected is not null)
            .Select(q => q.TagSelected!.Id)
            .Distinct()
            .ToList();

        var parts = new List<string>();
        if (tagIds.Count > 0)
            parts.Add($"tags__id__all={string.Join(",", tagIds)}&");

        var docIds = list
            .Where(q => q.Type == QueryType.Id && !string.IsNullOrWhiteSpace(q.SearchText))
            .Select(q => Uri.EscapeDataString(q.SearchText!.Trim()))
            .Distinct()
            .ToList();

        if (docIds.Count == 1)
            parts.Add($"id={docIds[0]}&");
        else if (docIds.Count > 1)
            parts.Add($"id__in={string.Join(",", docIds)}&");

        parts.AddRange(list
            .Where(q => q.Type != QueryType.Tag && q.Type != QueryType.Id)
            .Select(q => q.ToQueryParam())
            .Where(p => !string.IsNullOrEmpty(p)));

        return string.Concat(parts);
    }
}
