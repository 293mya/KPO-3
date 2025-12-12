// ============================================================================
// FileAnalysisService/Data/AnalysisDbContext.cs
// ============================================================================

using Microsoft.EntityFrameworkCore;
using FileAnalysisService.Models;
using System.Text.Json;

namespace FileAnalysisService.Data
{
    /// <summary>
    /// Entity Framework Core контекст для анализа плагиата
    /// </summary>
    public class AnalysisDbContext : DbContext
    {
        public AnalysisDbContext(DbContextOptions<AnalysisDbContext> options) : base(options)
        {
        }

        public DbSet<PlagiarismAnalysis> Analyses { get; set; }
        public DbSet<MatchedWork> MatchedWorks { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // PlagiarismAnalysis
            modelBuilder.Entity<PlagiarismAnalysis>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.WorkId).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Content).IsRequired();
                entity.Property(e => e.Status).IsRequired().HasDefaultValue("pending");
                entity.Property(e => e.CreatedAt).IsRequired();
                entity.Property(e => e.PlagiarismPercentage).HasDefaultValue(0);
                entity.Property(e => e.IsPlagiarized).HasDefaultValue(false);

                // JSON конвертация словаря
                entity.Property(e => e.KeywordFrequency)
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                        v => JsonSerializer.Deserialize<Dictionary<string, int>>(v, (JsonSerializerOptions)null)
                    );

                // Навигация
                entity.HasMany(e => e.MatchedWorks)
                      .WithOne()
                      .HasForeignKey(m => m.AnalysisId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // MatchedWork
            modelBuilder.Entity<MatchedWork>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.AnalysisId).IsRequired().HasMaxLength(1000);
                entity.Property(e => e.MatchedWorkId).IsRequired().HasMaxLength(1000);
                entity.Property(e => e.SimilarityPercentage).HasDefaultValue(0);
                entity.Property(e => e.SubmittedAt).IsRequired();

                // JSON конвертация List<string>
                entity.Property(e => e.MatchedPhrases)
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions)null),
                        v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions)null)
                    );

                entity.HasIndex(e => e.AnalysisId);
            });
        }
    }
}
