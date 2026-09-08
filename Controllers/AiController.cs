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

    [HttpPost("analyze")]
    public async Task<IActionResult> Analyze([FromBody] AiAnalyzeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.HostIp) || string.IsNullOrWhiteSpace(request.Prompt))
            return BadRequest("HostIp and Prompt are required.");

        var url = request.HostIp;
        if (!url.StartsWith("http")) url = "http://" + url;
        url = url.TrimEnd('/') + $"/message?model={Uri.EscapeDataString(request.Model ?? "")}&message={Uri.EscapeDataString(request.Prompt)}";

        try
        {
            var client = _httpClientFactory.CreateClient("AiClient");
            client.Timeout = TimeSpan.FromMinutes(10);
            
            // Send empty POST body since the params are in the query string
            var response = await client.PostAsync(url, new StringContent(""));
            
            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());
            }

            var content = await response.Content.ReadAsStringAsync();
            return Content(content, "text/plain");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.Message });
        }
    }
}

public class AiAnalyzeRequest
{
    public string HostIp { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
}
