using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WorkoutCalendar.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AiController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;

    public AiController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    [HttpGet("models")]
    public async Task<IActionResult> GetModels([FromQuery] string hostIp)
    {
        if (string.IsNullOrWhiteSpace(hostIp)) return BadRequest("Host IP is required.");

        var url = hostIp;
        if (!url.StartsWith("http")) url = "http://" + url;
        url = url.TrimEnd('/') + "/models";

        try
        {
            var client = _httpClientFactory.CreateClient("AiClient");
            client.Timeout = TimeSpan.FromSeconds(10);
            var response = await client.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "application/json");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _aiResults = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _aiErrors = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _aiRunning = new();

    [HttpPost("analyze")]
    public IActionResult Analyze([FromBody] AiAnalyzeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.HostIp) || string.IsNullOrWhiteSpace(request.Prompt))
            return BadRequest("HostIp and Prompt are required.");

        var taskId = Guid.NewGuid().ToString();
        _aiRunning[taskId] = true;

        _ = Task.Run(async () =>
        {
            try
            {
                var url = request.HostIp;
                if (!url.StartsWith("http")) url = "http://" + url;
                
                // Keep query string for compatibility, but also send JSON body to prevent URI Too Long issues
                url = url.TrimEnd('/') + $"/message?model={Uri.EscapeDataString(request.Model ?? "")}&message={Uri.EscapeDataString(request.Prompt)}";

                var client = _httpClientFactory.CreateClient("AiClient");
                client.Timeout = TimeSpan.FromMinutes(10);
                
                var payload = new {
                    model = request.Model,
                    message = request.Prompt,
                    prompt = request.Prompt,
                    max_tokens = 4096,
                    temperature = 0.7
                };
                var jsonContent = new StringContent(System.Text.Json.JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");

                var response = await client.PostAsync(url, jsonContent);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _aiErrors[taskId] = $"Error {response.StatusCode}: {content}";
                }
                else if (string.IsNullOrWhiteSpace(content))
                {
                    _aiErrors[taskId] = "The AI server returned an empty response (HTTP 200 with no content).";
                }
                else
                {
                    _aiResults[taskId] = content;
                }
            }
            catch (Exception ex)
            {
                _aiErrors[taskId] = ex.Message;
            }
            finally
            {
                _aiRunning[taskId] = false;
            }
        });

        return Ok(new { taskId });
    }

    [HttpGet("analyze/{taskId}")]
    public IActionResult GetAnalyzeStatus(string taskId)
    {
        if (_aiRunning.TryGetValue(taskId, out bool isRunning) && isRunning)
        {
            return StatusCode(202, new { status = "processing" });
        }

        if (_aiErrors.TryRemove(taskId, out string error))
        {
            return StatusCode(500, new { error });
        }

        if (_aiResults.TryRemove(taskId, out string result))
        {
            return Content(result, "text/plain");
        }

        return NotFound(new { error = "Task not found or expired." });
    }
}

public class AiAnalyzeRequest
{
    public string HostIp { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
}
