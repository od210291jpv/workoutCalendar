using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorkoutCalendar.Data;
using WorkoutCalendar.Models;

namespace WorkoutCalendar.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(ILogger<HomeController> logger, AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _logger = logger;
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var totalUsers     = await _userManager.Users.CountAsync();
        var totalWorkouts  = await _db.Workouts.CountAsync();
        var totalKm        = await _db.Workouts.SumAsync(w => (double?)(w.DistanceKm ?? 0)) ?? 0;
        var totalCalories  = await _db.Workouts.SumAsync(w => (long?)(w.CaloriesBurned ?? 0)) ?? 0;

        var vm = new HomeStatsViewModel
        {
            TotalUsers     = totalUsers,
            TotalWorkouts  = totalWorkouts,
            TotalKilometers = Math.Round(totalKm, 1),
            TotalCalories  = totalCalories
        };

        return View(vm);
    }

    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
