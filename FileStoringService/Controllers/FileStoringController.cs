// ============================================================================
// FileStoringService/Controllers/FileStoringController.cs
// ============================================================================

using Microsoft.AspNetCore.Mvc;
using FileStoringService.Data;
using FileStoringService.Models;
using Microsoft.AspNetCore.Http;
using System.Net.Http;
using System.Text.Json;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Linq;

namespace FileStoringService.Controllers
{
    /// <summary>
    /// Контроллер управления файлами и работами
    /// </summary>
    [ApiController]
    [Route("api")]
    public class FileStoringController : ControllerBase
    {
        private readonly WorkDbContext _dbContext;
        private readonly ILogger<FileStoringController> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private const string FileAnalysisServiceUrl = "http://file-analysis:5102";
        //private const string FileAnalysisServiceUrl = "http://localhost:5102";

        public FileStoringController(
            WorkDbContext dbContext,
            ILogger<FileStoringController> logger,
            IHttpClientFactory httpClientFactory)
        {
            _dbContext = dbContext;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        /// <summary>
        /// Проверка здоровья сервиса
        /// </summary>
        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new { status = "healthy", service = "FileStoringService", timestamp = DateTime.UtcNow });
        }

        /// <summary>
        /// Сдать работу на проверку
        /// </summary>
        [HttpPost("works/submit")]
        public async Task<IActionResult> SubmitWork([FromBody] SubmitWorkRequest request)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrWhiteSpace(request.Content))
                    return BadRequest(new { error = "StudentId и Content обязательны" });

                var work = new Work
                {
                    Id = Guid.NewGuid().ToString(),
                    StudentId = request.StudentId,
                    StudentName = request.StudentName ?? "Unknown",
                    AssignmentId = request.AssignmentId ?? "Unknown",
                    AssignmentName = request.AssignmentName ?? "Unknown",
                    Content = request.Content,
                    SubmittedAt = DateTime.UtcNow,
                    IsAnalyzed = false
                };

                _dbContext.Works.Add(work);
                await _dbContext.SaveChangesAsync();

                // Запустить анализ 
                Task.Run(() => StartAnalysisAsync(work.Id, work.Content));

                if (!work.IsAnalyzed)
                {
                    work.IsAnalyzed = true;
                    await _dbContext.SaveChangesAsync();
                }

                _logger.LogInformation($"Work submitted: {work.Id}");

                return CreatedAtAction(nameof(GetWork), new { id = work.Id }, new
                {
                    workId = work.Id,
                    studentId = work.StudentId,
                    submittedAt = work.SubmittedAt,
                    message = "Work submitted successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting work");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Загрузить файл работы
        /// </summary>
        [HttpPost("files/upload")]
        public async Task<IActionResult> UploadFile(IFormFile file, [FromForm] string workId)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return BadRequest(new { error = "File is required" });

                var work = await _dbContext.Works.FindAsync(workId);
                if (work == null)
                    return NotFound(new { error = "Work not found" });

                var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
                Directory.CreateDirectory(uploadsDir);

                var fileName = $"{work.Id}_{file.FileName}";
                var filePath = Path.Combine(uploadsDir, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                var fileRecord = new FileRecord
                {
                    Id = Guid.NewGuid().ToString(),
                    WorkId = workId,
                    FileName = file.FileName,
                    FilePath = filePath,
                    FileSize = file.Length,
                    ContentType = file.ContentType
                };

                _dbContext.Files.Add(fileRecord);
                work.FilePath = filePath;
                await _dbContext.SaveChangesAsync();

                _logger.LogInformation($"File uploaded: {fileRecord.Id}");

                return Ok(new
                {
                    fileId = fileRecord.Id,
                    workId = workId,
                    fileName = file.FileName,
                    fileSize = file.Length,
                    uploadedAt = fileRecord.UploadedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Получить работу по ID
        /// </summary>
        [HttpGet("works/{id}")]
        public async Task<IActionResult> GetWork(string id)
        {
            try
            {
                var work = await _dbContext.Works.FindAsync(id);
                if (work == null)
                    return NotFound(new { error = "Work not found" });

                return Ok(new
                {
                    workId = work.Id,
                    studentId = work.StudentId,
                    studentName = work.StudentName,
                    assignmentId = work.AssignmentId,
                    assignmentName = work.AssignmentName,
                    submittedAt = work.SubmittedAt,
                    isAnalyzed = work.IsAnalyzed
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting work");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Скачать файл работы
        /// </summary>
        [HttpGet("files/{id}/download")]
        public async Task<IActionResult> DownloadFile(string id)
        {
            try
            {
                var fileRecord = await _dbContext.Files.FindAsync(id);
                if (fileRecord == null)
                    return NotFound(new { error = "File not found" });

                var stream = System.IO.File.OpenRead(fileRecord.FilePath);
                return File(stream, fileRecord.ContentType, fileRecord.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading file");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Получить работы студента
        /// </summary>
        [HttpGet("works/student/{studentId}")]
        public async Task<IActionResult> GetStudentWorks(string studentId)
        {
            try
            {
                var works = _dbContext.Works.Where(w => w.StudentId == studentId).ToList();
                return Ok(works.Select(w => new
                {
                    workId = w.Id,
                    assignmentId = w.AssignmentId,
                    submittedAt = w.SubmittedAt,
                    isAnalyzed = w.IsAnalyzed
                }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting student works");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Получить работы по заданию
        /// </summary>
        [HttpGet("works/assignment/{assignmentId}")]
        public async Task<IActionResult> GetAssignmentWorks(string assignmentId)
        {
            try
            {
                var works = _dbContext.Works.Where(w => w.AssignmentId == assignmentId).ToList();
                return Ok(works.Select(w => new
                {
                    workId = w.Id,
                    studentId = w.StudentId,
                    studentName = w.StudentName,
                    submittedAt = w.SubmittedAt,
                    isAnalyzed = w.IsAnalyzed
                }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting assignment works");
                return StatusCode(500, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Запустить анализ работы
        /// </summary>
        private async Task StartAnalysisAsync(string workId, string content)
        {
            try
            {
                //await Task.Delay(1000); // Задержка для гарантии сохранения в БД
                _logger.LogInformation($"Analysis work: {workId}");
                _logger.LogInformation($"Analysis content: {content}");

                var requestBody = JsonSerializer.Serialize(new
                {
                    workId = workId,
                    content = content
                });

                _logger.LogInformation($"requestBody =: {requestBody}");

                var httpContent = new StringContent(requestBody, Encoding.UTF8, "application/json");

                _logger.LogInformation($"httpContent =: {httpContent}");

                // Создаём HttpClient через фабрику
                var client = _httpClientFactory.CreateClient();
                var response = await client.PostAsync($"{FileAnalysisServiceUrl}/api/analysis/start", httpContent);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation($"Analysis started for work: {workId}");
                }
                else
                {
                    _logger.LogWarning($"Failed to start analysis for work: {workId}. Status: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error starting analysis for work: {workId}");
            }
        }


    }

    public class SubmitWorkRequest
    {
        public string StudentId { get; set; }
        public string StudentName { get; set; }
        public string AssignmentId { get; set; }
        public string AssignmentName { get; set; }
        public string Content { get; set; }
    }
}

