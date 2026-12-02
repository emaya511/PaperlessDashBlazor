using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PaperlessDashBlazor.Models;

namespace PaperlessDashBlazor.Data;

// ── EF Core Entities (DB schema) ──────────────────────────────────────────

public class DBEntity
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
}

public class PageEntity : DBEntity
{
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Slug { get; set; } = string.Empty;

    public List<CardEntity> Cards { get; set; } = [];
}

public class CardEntity : DBEntity
{
    public int? DocId { get; set; }
    public string? DocName { get; set; }

    public Guid PageId { get; set; }

    [ForeignKey(nameof(PageId))]
    public PageEntity Page { get; set; } = null!;

    public List<QueryEntity> Queries { get; set; } = [];
}

public class QueryEntity : DBEntity
{
    public QueryType Type { get; set; } = QueryType.Tag;

    public int? TagId { get; set; }
    public string? TagName { get; set; }
    public string? SearchText { get; set; }

    public Guid CardId { get; set; }

    [ForeignKey(nameof(CardId))]
    public CardEntity Card { get; set; } = null!;
}

public class TagEntity : DBEntity
{
    public int PaperlessId { get; set; }

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public List<DocEntity> Docs { get; set; } = [];

    public TagEntity() { }

    public TagEntity(PaperlessTag tag)
    {
        PaperlessId = tag.Id;
        Name = tag.Name;
    }
}

public class DocEntity : DBEntity
{
    public int PaperlessId { get; set; }

    [Required, MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    public DateTime? Created { get; set; }
    public string? PreviewImage { get; set; }

    public List<TagEntity> Tags { get; set; } = [];

    public DocEntity() { }

    public DocEntity(PaperlessDocument doc, string? previewImage = null)
    {
        PaperlessId = doc.Id;
        Title = doc.Title;
        Created = doc.Created;
        PreviewImage = previewImage;
    }
}
