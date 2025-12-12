// ============================================================================
// FileStoringService/Models/Models.cs
// ============================================================================

using System;
using System.ComponentModel.DataAnnotations;

namespace FileStoringService.Models
{
    /// <summary>
    /// Сущность работы студента
    /// </summary>
    public class Work
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string StudentId { get; set; }

        [Required]
        public string StudentName { get; set; }

        [Required]
        public string AssignmentId { get; set; }

        [Required]
        public string AssignmentName { get; set; }

        [Required]
        public string Content { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public string? FilePath { get; set; }

        public bool IsAnalyzed { get; set; } = false;
    }

    /// <summary>
    /// Сущность файла
    /// </summary>
    public class FileRecord
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string WorkId { get; set; }

        [Required]
        public string FileName { get; set; }

        [Required]
        public string FilePath { get; set; }

        public long FileSize { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

        public string ContentType { get; set; } = "text/plain";
    }
}
