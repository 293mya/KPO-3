// ============================================================================
// FileAnalysisService/Controllers/AnalysisController.cs
// ============================================================================

using Microsoft.AspNetCore.Mvc;
using FileAnalysisService.Data;
using FileAnalysisService.Models;
using FileAnalysisService.Services;
using System.Text.Json;
using System.Threading.Tasks;
using System.Net.Http;

namespace FileAnalysisService.Controllers
{
    /// <summary>
    /// Контроллер анализа плагиата
    /// </summary>
    [ApiController]
    [Route("api")]
    public class AnalysisController : ControllerBase
    {
        private readonly AnalysisDbContext _dbContext;
        private readonly ILogger<AnalysisController> _logger;
        private readonly PlagiarismAnalyzer _analyzer;

        public AnalysisController(AnalysisDbContext dbContext, ILogger<AnalysisController> logger, PlagiarismAnalyzer analyzer)
        {
            _dbContext = dbContext;
            _logger = logger;
            _analyzer = analyzer;
        }

        /// <summary>
        /// Проверка здоровья сервиса
        /// </summary>
        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new { status = "healthy", service = "FileAnalysisService", timestamp = DateTime.UtcNow });
        }

        /// <summary>
        /// Запустить анализ работы
        /// </summary>
        [HttpPost("analysis/start")]
        public async Task<IActionResult> StartAnalysis([FromBody] JsonElement request)
        //public IActionResult StartAnalysis([FromBody] JsonElement request)
        {
            try
            {
                var workId = request.GetProperty("workId").GetString();
                var content = request.GetProperty("content").GetString();

                if (string.IsNullOrWhiteSpace(workId) || string.IsNullOrWhiteSpace(content))
                    return BadRequest(new { error = "workId and content are required" });

                await _analyzer.AnalyzeWorkAsync(workId, content);
                //_analyzer.AnalyzeWorkAsync(workId, content);
                _logger.LogInformation($"Analysis completed for work: {workId}");

                return Ok(new
                {
                    message = "Analysis completed",
                    workId = workId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error starting analysis");
                return StatusCode(500, new { error = ex.Message });
            }
        }


        /// <summary>
        /// Получить статус анализа
        /// </summary>
        [HttpGet("analysis/{analysisId}/status")]
        public async Task<IActionResult> GetAnalysisStatus(string analysisId)
        {
            try
            {
                var analysis = await _dbContext.Analyses.FindAsync(analysisId);
                if (analysis == null)
                    return NotFound(new { error = "Analysis not found" });

                return Ok(new
                {
                    analysisId = analysis.Id,
                    workId = analysis.WorkId,
                    status = analysis.Status,
                    plagiarismPercentage = analysis.PlagiarismPercentage,
                    isPlagiarized = analysis.IsPlagiarized,
                    createdAt = analysis.CreatedAt,
                    completedAt = analysis.CompletedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting analysis status");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Получить отчет по работе
        /// </summary>
        [HttpGet("reports/work/{workId}")]
        public async Task<IActionResult> GetWorkReport(string workId)
        {
            try
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync();
                var analysis = _dbContext.Analyses.FirstOrDefault(a => a.WorkId == workId);
                if (analysis == null)
                    return NotFound(new { error = "Analysis for this work not found" });


                var matchInfos = analysis.MatchedWorks?
                    .Select(m => (object)new
                    {
                        matchedWorkId = m.MatchedWorkId,
                        studentName = m.StudentName,
                        similarity = m.SimilarityPercentage,
                        submittedAt = m.SubmittedAt
                    })
                    .ToList();
                await transaction.CommitAsync();

                return Ok(new
                {
                    analysisId = analysis.Id,
                    workId = analysis.WorkId,
                    status = analysis.Status,
                    plagiarismPercentage = analysis.PlagiarismPercentage,
                    isPlagiarized = analysis.IsPlagiarized,
                    matches = matchInfos ?? new List<object>(),
                    keywords = analysis.KeywordFrequency ?? new Dictionary<string, int>(),
                    createdAt = analysis.CreatedAt,
                    completedAt = analysis.CompletedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting work report");
                return StatusCode(500, new { error = ex.Message });
            }
        }
        

        /// <summary>
        /// Получить облако слов (Word Cloud) через QuickChart API
        /// </summary>
        /// </summary>
        [HttpGet("reports/{workId}/word-cloud")]
        public async Task<IActionResult> GetWordCloud(string workId)
        {
            try
            {
                var analysis = _dbContext.Analyses.FirstOrDefault(a => a.WorkId == workId);
                if (analysis == null)
                    return NotFound(new { error = "Analysis not found" });

                if (analysis.KeywordFrequency == null || analysis.KeywordFrequency.Count == 0)
                    return BadRequest(new { error = "No keywords available" });

                // Форматирование для QuickChart Word Cloud API
                var labels = analysis.KeywordFrequency.Keys.ToList();
                var data = analysis.KeywordFrequency.Values.ToList();

                // Создание URL для QuickChart
                var chartData = new
                {
                    type = "wordCloud",
                    data = new
                    {
                        labels = labels,
                        datasets = new[]
                        {
                            new
                            {
                                label = $"Word Cloud for {workId}",
                                data = data
                            }
                        }
                    },
                    options = new
                    {
                        title = new { display = true, text = "Keyword Distribution" },
                        plugins = new { legend = new { display = false } }
                    }
                };

                var quickChartUrl = $"https://quickchart.io/wordcloud?format=png&width=800&height=600&text={FormatTextForWordCloud(analysis.KeywordFrequency)}";

                return Ok(new
                {
                    workId = workId,
                    chartUrl = quickChartUrl,
                    keywords = analysis.KeywordFrequency,
                    title = "Word Cloud",
                    message = "Use the chartUrl in an <img> tag or download it"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating word cloud");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Получить отчеты по заданию
        /// </summary>
        [HttpGet("reports/assignment/{assignmentId}")]
        public async Task<IActionResult> GetAssignmentReports(string assignmentId)
        {
            try
            {
                var reports = _dbContext.Analyses
                    .Where(a => a.Status == "completed")
                    .ToList()
                    .GroupBy(a => a.WorkId)
                    .Select(g => new
                    {
                        workId = g.Key,
                        plagiarismPercentage = g.First().PlagiarismPercentage,
                        isPlagiarized = g.First().IsPlagiarized,
                        createdAt = g.First().CreatedAt
                    })
                    .ToList();

                return Ok(new
                {
                    assignmentId = assignmentId,
                    totalReports = reports.Count,
                    reports = reports
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting assignment reports");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Форматирование текста для QuickChart Word Cloud
        /// </summary>
        private string FormatTextForWordCloud(Dictionary<string, int> keywords)
        {
            var result = string.Join(" ", keywords.SelectMany(kv => Enumerable.Repeat(kv.Key, kv.Value)));
            return Uri.EscapeDataString(result.Substring(0, Math.Min(result.Length, 500)));
        }
    }
}
