using Microsoft.EntityFrameworkCore;

namespace TgChannelLib.Model;

public class ChannelContext : DbContext
{
    public DbSet<Post> Posts { get; set; }
    public DbSet<Media> Media { get; set; }
    public DbSet<Comment> Comments { get; set; }
    public DbSet<MetadataCache> Cache { get; set; }
    public DbSet<Recognition> Recognitions { get; set; }
    public DbSet<ChannelMetadata> ChannelMetadata { get; set; }

    public ChannelContext(DbContextOptions<ChannelContext> options) : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseLazyLoadingProxies(false);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Media>()
            .Property(m => m.Type)
            .HasConversion<int>();

        modelBuilder.Entity<MetadataCache>()
            .HasIndex(c => c.Path)
            .IsUnique();

        modelBuilder.Entity<Item>()
            .HasIndex(i => i.DirPath)
            .IsUnique();

        modelBuilder.Entity<Item>()
            .HasIndex(i => i.TelegramId)
            .IsUnique();

        modelBuilder.Entity<ChannelMetadata>()
            .Property(m => m.ChannelId)
            .ValueGeneratedNever();
    }
}
