using Microsoft.EntityFrameworkCore;
using PaperlessDashBlazor.Data;
using PaperlessDashBlazor.Models;

namespace PaperlessDashBlazor.Services;

/// <summary>
/// Thin DB-only service. No business logic, no events.
/// One per Blazor circuit (Scoped). Each call gets a short-lived DbContext.
/// </summary>
public class DashboardDbService(IDbContextFactory<AppDbContext> dbFactory)
{
    // ── Pages ────────────────────────────────────────────────────────────────

    public async Task<List<PageEntity>> GetPagesAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Pages.AsNoTracking().OrderBy(p => p.Title).ToListAsync();
    }

    public async Task<PageEntity?> GetPageWithCardsAsync(string slug)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Pages
                       .Include(p => p.Cards)
                           .ThenInclude(c => c.Queries)
                       .FirstOrDefaultAsync(p => p.Slug == slug);
    }

    public async Task<PageEntity> AddPageAsync(string title)
    {
        await using var db = await dbFactory.CreateDbContextAsync();

        var slug = GenerateSlug(title);
        var existing = await db.Pages.CountAsync(p => p.Slug.StartsWith(slug));
        if (existing > 0) slug = $"{slug}-{existing}";

        var page = new PageEntity { Title = title, Slug = slug };
        db.Pages.Add(page);
        await db.SaveChangesAsync();
        return page;
    }

    public async Task DeletePageAsync(Guid pageId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var page = await db.Pages.FindAsync(pageId);
        if (page is null) return;
        db.Pages.Remove(page);   // cascade deletes cards
        await db.SaveChangesAsync();
    }

    // ── Cards ────────────────────────────────────────────────────────────────

    public async Task<CardEntity> AddDocCardAsync(Guid pageId, int docId, string docName, List<QueryEntity>? queries = null)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var card = new CardEntity
        {
            PageId  = pageId,
            DocId   = docId,
            DocName = docName,
            Queries = queries ?? []
        };
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        return card;
    }

    public async Task UpdateCardQueriesAsync(Guid cardId, List<QueryEntity> queries)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var existing = await db.Queries.Where(q => q.CardId == cardId).ToListAsync();
        db.Queries.RemoveRange(existing);

        foreach (var q in queries)
        {
            q.Id = Guid.NewGuid();
            q.CardId = cardId;
        }
        db.Queries.AddRange(queries);
        await db.SaveChangesAsync();
    }

    public async Task DeleteCardAsync(Guid cardId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var card = await db.Cards.FindAsync(cardId);
        if (card is null) return;
        db.Cards.Remove(card);
        await db.SaveChangesAsync();
    }

    // ── Tags & Docs ──────────────────────────────────────────────────────────

    public async Task<List<TagEntity>> GetTagsAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
    }

    public async Task UpsertTagsAsync(IEnumerable<TagEntity> tags)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var existing = await db.Tags.ToDictionaryAsync(t => t.PaperlessId);

        foreach (var tag in tags)
        {
            if (existing.TryGetValue(tag.PaperlessId, out var entity))
            {
                entity.Name = tag.Name;
                entity.Colour = tag.Colour;
                entity.DocumentCount = tag.DocumentCount;
            }
            else
            {
                db.Tags.Add(new TagEntity
                {
                    PaperlessId = tag.PaperlessId,
                    Name = tag.Name,
                    Colour = tag.Colour,
                    DocumentCount = tag.DocumentCount
                });
            }
        }

        await db.SaveChangesAsync();
    }

    public async Task<List<DocEntity>> GetDocsAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Docs.AsNoTracking().Include(d => d.Tags).OrderByDescending(d => d.Created).ToListAsync();
    }

    public async Task<DocEntity?> GetDocByPaperlessIdAsync(int paperlessId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Docs.AsNoTracking().Include(d => d.Tags)
                             .FirstOrDefaultAsync(d => d.PaperlessId == paperlessId);
    }

    public async Task UpsertDocsAsync(IEnumerable<DocEntity> docs)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var existingDocs = await db.Docs.Include(d => d.Tags).ToDictionaryAsync(d => d.PaperlessId);
        var allTags = await db.Tags.ToDictionaryAsync(t => t.PaperlessId);

        foreach (var doc in docs)
        {
            var docTags = doc.Tags
                .Where(t => allTags.ContainsKey(t.PaperlessId))
                .Select(t => allTags[t.PaperlessId])
                .ToList();

            if (existingDocs.TryGetValue(doc.PaperlessId, out var entity))
            {
                entity.Title = doc.Title;
                entity.Created = doc.Created;
                entity.Correspondent = doc.Correspondent;
                entity.Tags = docTags;
            }
            else
            {
                db.Docs.Add(new DocEntity
                {
                    PaperlessId = doc.PaperlessId,
                    Title = doc.Title,
                    Created = doc.Created,
                    Correspondent = doc.Correspondent,
                    Tags = docTags
                });
            }
        }

        await db.SaveChangesAsync();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static string GenerateSlug(string title)
    {
        var slug = new string(
            title.ToLowerInvariant()
                 .Select(c => char.IsLetterOrDigit(c) ? c : '-')
                 .ToArray()
        ).Trim('-');

        return string.IsNullOrWhiteSpace(slug) ? "page" : slug;
    }
}
