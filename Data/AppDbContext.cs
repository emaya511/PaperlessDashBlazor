using Microsoft.EntityFrameworkCore;

namespace PaperlessDashBlazor.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<PageEntity> Pages { get; set; }
    public DbSet<CardEntity> Cards { get; set; }
    public DbSet<QueryEntity> Queries { get; set; }
    public DbSet<DocEntity> Docs { get; set; }
    public DbSet<TagEntity> Tags { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PageEntity>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.Slug).IsUnique();
            entity.Property(p => p.Title).IsRequired().HasMaxLength(200);
            entity.Property(p => p.Slug).IsRequired().HasMaxLength(200);

            entity.HasMany(p => p.Cards)
                  .WithOne(c => c.Page)
                  .HasForeignKey(c => c.PageId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CardEntity>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.HasMany(c => c.Queries)
                  .WithOne(q => q.Card)
                  .HasForeignKey(q => q.CardId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QueryEntity>(entity =>
        {
            entity.HasKey(q => q.Id);
            entity.Property(q => q.Type).HasConversion<string>();
        });

        modelBuilder.Entity<TagEntity>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.HasIndex(t => t.PaperlessId).IsUnique();
        });

        modelBuilder.Entity<DocEntity>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.HasIndex(d => d.PaperlessId).IsUnique();
            entity.HasMany(d => d.Tags)
                  .WithMany(t => t.Docs);
        });
    }
}
