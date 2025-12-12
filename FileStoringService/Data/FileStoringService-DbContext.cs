// ============================================================================
// FileStoringService/Data/WorkDbContext.cs
// ============================================================================

using Microsoft.EntityFrameworkCore;
using FileStoringService.Models;

namespace FileStoringService.Data
{
    /// <summary>
    /// Entity Framework Core контекст для хранения работ
    /// </summary>
    public class WorkDbContext : DbContext
    {
        public WorkDbContext(DbContextOptions<WorkDbContext> options) : base(options)
        {
        }

        public DbSet<Work> Works { get; set; }
        public DbSet<FileRecord> Files { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Конфигурация Work
            modelBuilder.Entity<Work>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.StudentId).IsRequired().HasMaxLength(50);
                entity.Property(e => e.StudentName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.AssignmentId).IsRequired().HasMaxLength(50);
                entity.Property(e => e.AssignmentName).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Content).IsRequired();
                entity.Property(e => e.SubmittedAt).IsRequired();
                entity.Property(e => e.IsAnalyzed).IsRequired().HasDefaultValue(false);

                // Индексы для быстрого поиска
                entity.HasIndex(e => e.StudentId);
                entity.HasIndex(e => e.AssignmentId);
                entity.HasIndex(e => new { e.StudentId, e.AssignmentId });
            });

            // Конфигурация FileRecord
            modelBuilder.Entity<FileRecord>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.WorkId).IsRequired().HasMaxLength(50);
                entity.Property(e => e.FileName).IsRequired().HasMaxLength(500);
                entity.Property(e => e.FilePath).IsRequired();
                entity.Property(e => e.ContentType).HasDefaultValue("text/plain");

                // Индекс для поиска по WorkId
                entity.HasIndex(e => e.WorkId);
            });
        }
    }
}
