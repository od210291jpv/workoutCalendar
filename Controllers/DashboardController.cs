using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WorkoutCalendar.Controllers;

/// <summary>
/// Personal statistics dashboard.
/// Full implementation is provided in a later step.
/// </summary>
[Authorize]
public class DashboardController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
