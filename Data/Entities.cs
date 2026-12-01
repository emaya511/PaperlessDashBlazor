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

    public int Colour { get; set; }
    public int DocumentCount { get; set; }

    [NotMapped]
    public string CssColour => Colour switch
    {
        1  => "#a6cee3",
        2  => "#1f78b4",
        3  => "#b2df8a",
        4  => "#33a02c",
        5  => "#fb9a99",
        6  => "#e31a1c",
        7  => "#fdbf6f",
        8  => "#ff7f00",
        9  => "#cab2d6",
        10 => "#6a3d9a",
        11 => "#ffff99",
        12 => "#b15928",
        13 => "#8dd3c7",
        14 => "#bc80bd",
        15 => "#ccebc5",
        16 => "#ffed6f",
        _  => "#aaaaaa"
    };

    public List<DocEntity> Docs { get; set; } = [];
}

public class DocEntity : DBEntity
{
    public int PaperlessId { get; set; }

    [Required, MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    public DateTime? Created { get; set; }
    public int? Correspondent { get; set; }

    public List<TagEntity> Tags { get; set; } = [];
}
