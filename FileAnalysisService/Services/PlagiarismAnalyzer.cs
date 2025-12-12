// ============================================================================
// FileAnalysisService/Services/PlagiarismAnalyzer.cs
// ============================================================================

using FileAnalysisService.Data;
using FileAnalysisService.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace FileAnalysisService.Services
{
    /// <summary>
    /// Сервис анализа плагиата с использованием алгоритма Жаккара
    /// </summary>
    public class PlagiarismAnalyzer
    {
        private readonly AnalysisDbContext _dbContext;
        private readonly ILogger<PlagiarismAnalyzer> _logger;
        private const double PlagiarismThreshold = 0.3; // 30%

        public PlagiarismAnalyzer(AnalysisDbContext dbContext, ILogger<PlagiarismAnalyzer> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        /// <summary>
        /// Главный алгоритм анализа поиска плагиата
        /// </summary>
        public async Task<PlagiarismAnalysis> AnalyzeWorkAsync(string workId, string content)
        //public PlagiarismAnalysis AnalyzeWorkAsync(string workId, string content)
        {
            try
            {
                var analysis = new PlagiarismAnalysis
                {
                    Id = Guid.NewGuid().ToString(),
                    WorkId = workId,
                    Content = content,
                    Status = "analyzing",
                    CreatedAt = DateTime.UtcNow,
                    MatchedWorks = new List<MatchedWork>(),
                    KeywordFrequency = new Dictionary<string, int>()
                };

                await using var transaction = await _dbContext.Database.BeginTransactionAsync();
                // Сначала сохранить сам анализ, чтобы он точно попал в БД
                _dbContext.Analyses.AddAsync(analysis);
                await _dbContext.SaveChangesAsync();

                // Нормализовать текст
                var normalizedContent = NormalizeText(content);
                var keywords = ExtractKeywords(normalizedContent);
                analysis.KeywordFrequency = keywords;

                // Получить все предыдущие анализы для сравнения
                //_dbContext.
                //var existingAnalyses =  _dbContext.Analyses
                //    .Where(a => a.Status == "completed")
                //    .ToList();
                var existingAnalyses = await _dbContext.Analyses
                    .Where(a => a.Status == "completed")
                    .ToListAsync();

                _logger.LogInformation($"Check existing: {existingAnalyses.Count()}, works");

                double maxSimilarity = 0;
                var matchedWorks = new List<MatchedWork>();

                // Сравнить с каждой предыдущей работой
                foreach (var existingAnalysis in existingAnalyses)
                {
                    var similarity = CalculateSimilarity(normalizedContent, existingAnalysis.Content);
                    _logger.LogInformation($"Find proximity text1: {normalizedContent}, text2: {existingAnalysis.Content}");

                    if (similarity > PlagiarismThreshold)
                    {
                        maxSimilarity = Math.Max(maxSimilarity, similarity);

                        var matchedWork = new MatchedWork
                        {
                            Id = Guid.NewGuid().ToString(),
                            AnalysisId = analysis.Id,
                            MatchedWorkId = existingAnalysis.WorkId,
                            SimilarityPercentage = similarity * 100,
                            SubmittedAt = existingAnalysis.CreatedAt,
                            StudentName = "Unknown Student",
                            MatchedPhrases = new List<string>()
                        };

                        matchedWorks.Add(matchedWork);
                    }
                }

                // Установить результаты анализа
                analysis.PlagiarismPercentage = maxSimilarity * 100;
                analysis.IsPlagiarized = maxSimilarity >= PlagiarismThreshold;
                analysis.MatchedWorks = matchedWorks;
                analysis.Status = "completed";
                analysis.CompletedAt = DateTime.UtcNow;

                // Сохранить в БД
                _logger.LogInformation($"Save work in analyze bd: {workId}");
                //_dbContext.Analyses.Add(analysis);
                //await _dbContext.SaveChangesAsync();
                //_dbContext.SaveChanges();
                // Обновить запись и сохранить изменения
                _dbContext.Analyses.Update(analysis);
                await _dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation($"Analysis completed for work: {workId}, plagiarism: {analysis.PlagiarismPercentage:F2}%");

                return analysis;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error analyzing work: {workId}");
                throw;
            }
        }

        /// <summary>
        /// Извлечение ключевых слов из текста
        /// </summary>
        private Dictionary<string, int> ExtractKeywords(string text)
        {
            var keywords = new Dictionary<string, int>();
            var words = text.Split(new[] { ' ', '\n', '\r', '\t', '.', ',', '!', '?', ';', ':' }, 
                StringSplitOptions.RemoveEmptyEntries);

            var stopWords = new HashSet<string>
            {
                "и", "в", "во", "не", "что", "он", "она", "оно", "они", "ты", "вы", "я", "мы",
                "он", "она", "они", "ты", "вы", "я", "мы", "у", "он", "она", "оно", "они",
                "the", "a", "an", "and", "or", "but", "in", "on", "at", "to", "for", "of",
                "is", "are", "was", "were", "be", "been", "being", "have", "has", "had"
            };

            foreach (var word in words)
            {
                var lowerWord = word.ToLower();

                if (lowerWord.Length > 3 && !stopWords.Contains(lowerWord))
                {
                    if (keywords.ContainsKey(lowerWord))
                        keywords[lowerWord]++;
                    else
                        keywords[lowerWord] = 1;
                }
            }

            return keywords.OrderByDescending(x => x.Value)
                          .Take(50)
                          .ToDictionary(x => x.Key, x => x.Value);
        }

        /// <summary>
        /// Расчет сходства двух текстов (коэффициент Жаккара)
        /// </summary>
        private double CalculateSimilarity(string text1, string text2)
        {
            var words1 = GetWordSet(text1);
            var words2 = GetWordSet(text2);

            if (words1.Count == 0 && words2.Count == 0)
                return 1.0;

            if (words1.Count == 0 || words2.Count == 0)
                return 0.0;

            var intersection = words1.Intersect(words2).Count();
            var union = words1.Union(words2).Count();

            return (double)intersection / union;
        }

        /// <summary>
        /// Получить набор уникальных слов из текста
        /// </summary>
        private HashSet<string> GetWordSet(string text)
        {
            var words = text.Split(new[] { ' ', '\n', '\r', '\t', '.', ',', '!', '?', ';', ':' }, 
                StringSplitOptions.RemoveEmptyEntries);

            return new HashSet<string>(words.Select(w => w.ToLower())
                .Where(w => w.Length > 2));
        }

        /// <summary>
        /// Нормализация текста
        /// </summary>
        private string NormalizeText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // Привести к нижнему регистру
            var normalized = text.ToLower();

            // Убрать лишние пробелы
            normalized = System.Text.RegularExpressions.Regex.Replace(normalized, @"\s+", " ");

            return normalized.Trim();
        }
    }
}
