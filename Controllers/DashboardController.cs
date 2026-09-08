using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutCalendar.Services;

namespace WorkoutCalendar.Controllers;

/// <summary>
/// Personal statistics dashboard with charts and achievements.
/// </summary>
[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly Microsoft.AspNetCore.Identity.UserManager<WorkoutCalendar.Models.ApplicationUser> _userManager;

    public DashboardController(
        IDashboardService dashboardService,
        Microsoft.AspNetCore.Identity.UserManager<WorkoutCalendar.Models.ApplicationUser> userManager)
    {
        _dashboardService = dashboardService;
        _userManager = userManager;
    }

    /// <summary>
    /// Renders the dashboard page.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user != null)
        {
            ViewBag.AiHostIp = user.AiHostIp;
            ViewBag.AiModel = user.AiModel;
        }
        return View();
    }

    /// <summary>
    /// Returns combined JSON data for all dashboard widgets.
    /// Query params: year (default: current), month (default: current).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ChartData(int? year, int? month)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
        {
            return Unauthorized();
        }

        var y = year ?? DateTime.Now.Year;
        var m = month ?? DateTime.Now.Month;

        if (m < 1 || m > 12)
        {
            return BadRequest("Month must be between 1 and 12.");
        }

        var data = await _dashboardService.GetChartDataAsync(userId, y, m);
        return Json(data);
    }
}
