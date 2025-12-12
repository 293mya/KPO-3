// ============================================================================
// APIGateway/Controllers/GatewayController.cs
// ============================================================================

using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace APIGateway.Controllers
{
    /// <summary>
    /// API Gateway - центральный маршрутизатор всех запросов
    /// </summary>
    [ApiController]
    [Route("api")]
    public class GatewayController : ControllerBase
    {
        private readonly HttpClient _httpClient;
        private const string FileStoringServiceUrl = "http://file-storing:5101";
        private const string FileAnalysisServiceUrl = "http://file-analysis:5102";
        //private const string FileStoringServiceUrl  = "http://localhost:5101";
        //private const string FileAnalysisServiceUrl = "http://localhost:5102";

        public GatewayController(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <summary>
        /// Проверка здоровья системы
        /// </summary>
        [HttpGet("health")]
        public async Task<IActionResult> Health()
        {
            try
            {
                var fileStoringHealth = await _httpClient.GetAsync($"{FileStoringServiceUrl}/api/health");
                var fileAnalysisHealth = await _httpClient.GetAsync($"{FileAnalysisServiceUrl}/api/health");

                return Ok(new
                {
                    gateway = "healthy",
                    fileStoringService = fileStoringHealth.IsSuccessStatusCode ? "healthy" : "unhealthy",
                    fileAnalysisService = fileAnalysisHealth.IsSuccessStatusCode ? "healthy" : "unhealthy",
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                return StatusCode(503, new { error = ex.Message });
            }
        }

        /// <summary>
        /// Сдать работу на проверку
        /// </summary>
        [HttpPost("works/submit")]
        public async Task<IActionResult> SubmitWork([FromBody] dynamic request)
        {
            try
            {
                var jsonString = JsonSerializer.Serialize(request);
                var content = new StringContent(jsonString, System.Text.Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{FileStoringServiceUrl}/api/works/submit", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var parsedResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    return Ok(parsedResponse);
                }

                return StatusCode((int)response.StatusCode, responseContent);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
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
                using (var content = new MultipartFormDataContent())
                {
                    using (var fileStream = file.OpenReadStream())
                    {
                        content.Add(new StreamContent(fileStream), "file", file.FileName);
                        content.Add(new StringContent(workId), "workId");

                        var response = await _httpClient.PostAsync($"{FileStoringServiceUrl}/api/files/upload", content);
                        var responseContent = await response.Content.ReadAsStringAsync();

                        if (response.IsSuccessStatusCode)
                        {
                            var parsedResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                            return Ok(parsedResponse);
                        }

                        return StatusCode((int)response.StatusCode, responseContent);
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Получить отчет по работе
        /// </summary>
        [HttpGet("works/{workId}/reports")]
        public async Task<IActionResult> GetWorkReports(string workId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{FileAnalysisServiceUrl}/api/reports/work/{workId}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var parsedResponse = JsonSerializer.Deserialize<JsonElement>(content);
                    return Ok(parsedResponse);
                }

                return StatusCode((int)response.StatusCode, content);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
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
                var response = await _httpClient.GetAsync($"{FileAnalysisServiceUrl}/api/analysis/{analysisId}/status");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var parsedResponse = JsonSerializer.Deserialize<JsonElement>(content);
                    return Ok(parsedResponse);
                }

                return StatusCode((int)response.StatusCode, content);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Получить облако слов для работы
        /// </summary>
        [HttpGet("reports/{workId}/word-cloud")]
        public async Task<IActionResult> GetWordCloud(string workId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{FileAnalysisServiceUrl}/api/reports/{workId}/word-cloud");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    //var parsedResponse = JsonSerializer.Deserialize<JsonElement>(content);
                    //return Ok(parsedResponse);
                    using var doc = JsonDocument.Parse(content);
                    var root = doc.RootElement;

                    if (!root.TryGetProperty("chartUrl", out var chartUrlElement) ||
                        chartUrlElement.ValueKind != JsonValueKind.String)
                    {
                        return StatusCode(500, new { error = "chartUrl not found in response" });
                    }

                    var chartUrl = chartUrlElement.GetString();

                    var html = $@"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""utf-8"" />
    <title>Word Cloud for {workId}</title>
</head>
<body>
    <h1>Word Cloud for work {workId}</h1>
    <img src=""{chartUrl}"" alt=""Word Cloud"" />
</body>
</html>";

                    return Content(html, "text/html");

                }

                return StatusCode((int)response.StatusCode, content);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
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
                var response = await _httpClient.GetAsync($"{FileAnalysisServiceUrl}/api/reports/assignment/{assignmentId}");
                var content = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var parsedResponse = JsonSerializer.Deserialize<JsonElement>(content);
                    return Ok(parsedResponse);
                }

                return StatusCode((int)response.StatusCode, content);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
