// ============================================================================
// FileAnalysisService/Models/Models.cs
// ============================================================================

using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace FileAnalysisService.Models
{
    /// <summary>
    /// Сущность анализа на плагиат
    /// </summary>
    public class PlagiarismAnalysis
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string WorkId { get; set; }

        [Required]
        public string Content { get; set; }

        public string Status { get; set; } = "pending"; // pending, analyzing, completed, failed

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? CompletedAt { get; set; }

        public double PlagiarismPercentage { get; set; } = 0;

        public bool IsPlagiarized { get; set; } = false;

        public List<MatchedWork>? MatchedWorks { get; set; } = new List<MatchedWork>();

        public Dictionary<string, int>? KeywordFrequency { get; set; } = new Dictionary<string, int>();

        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// Совпадающая работа
    /// </summary>
    public class MatchedWork
    {
        [Key]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [Required]
        public string AnalysisId { get; set; }

        [Required]
        public string MatchedWorkId { get; set; }

        public string StudentName { get; set; }

        public double SimilarityPercentage { get; set; }

        public DateTime SubmittedAt { get; set; }

        public List<string>? MatchedPhrases { get; set; } = new List<string>();
    }

    /// <summary>
    /// Результат анализа
    /// </summary>
    public class AnalysisResult
    {
        public string AnalysisId { get; set; }
        public string WorkId { get; set; }
        public string Status { get; set; }
        public double PlagiarismPercentage { get; set; }
        public bool IsPlagiarized { get; set; }
        public List<MatchInfo> Matches { get; set; } = new List<MatchInfo>();
        public Dictionary<string, int> Keywords { get; set; } = new Dictionary<string, int>();
        public DateTime CompletedAt { get; set; }
    }

    /// <summary>
    /// Информация о совпадении
    /// </summary>
    public class MatchInfo
    {
        public string MatchedWorkId { get; set; }
        public string StudentName { get; set; }
        public double Similarity { get; set; }
        public DateTime SubmittedAt { get; set; }
    }
}
