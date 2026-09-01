using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutCalendar.DTOs.Workout;
using WorkoutCalendar.Models.Enums;
using Microsoft.EntityFrameworkCore;
using WorkoutCalendar.Services;

namespace WorkoutCalendar.Controllers;

/// <summary>
/// Workout CRUD + calendar data endpoints.
/// All actions require an authenticated user and enforce ownership.
/// </summary>
[Authorize]
public class WorkoutController : Controller
{
    private readonly IWorkoutService _workoutService;

    public WorkoutController(IWorkoutService workoutService)
    {
        _workoutService = workoutService;
    }

    /// <summary>
    /// Extracts the current user's ID from the authentication cookie.
    /// </summary>
    private string CurrentUserId =>
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? throw new InvalidOperationException("User identity not found.");

    // ──────────────────────────────────────────────
    //  Index – list of all workouts (simple table)
    // ──────────────────────────────────────────────
    [HttpGet]
    public IActionResult Index()
    {
        // Calendar view – data is loaded via AJAX from /Workout/CalendarData
        return View();
    }

    // ──────────────────────────────────────────────
    //  Create
    // ──────────────────────────────────────────────
    [HttpGet]
    public IActionResult Create(string? date = null)
    {
        var workoutDate = DateTime.Today;
        if (date != null && DateTime.TryParse(date, out var parsed))
        {
            workoutDate = parsed;
        }
        var dto = new WorkoutCreateDto { WorkoutDate = workoutDate };
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkoutCreateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var userId = CurrentUserId;
        await _workoutService.CreateAsync(dto, userId);

        TempData["SuccessMessage"] = "Workout created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // ──────────────────────────────────────────────
    //  Edit
    // ──────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = CurrentUserId;
        var workout = await _workoutService.GetByIdAsync(id, userId);

        if (workout == null)
        {
            return NotFound();
        }

        var dto = new WorkoutUpdateDto
        {
            WorkoutDate = workout.WorkoutDate,
            WorkoutType = workout.WorkoutType,
            DistanceKm = workout.DistanceKm,
            CaloriesBurned = workout.CaloriesBurned,
            DurationMinutes = workout.DurationMinutes,
            Notes = workout.Notes
        };

        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, WorkoutUpdateDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        var userId = CurrentUserId;
        var updated = await _workoutService.UpdateAsync(dto, id, userId);

        if (updated == null)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Workout updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // ──────────────────────────────────────────────
    //  Details
    // ──────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = CurrentUserId;
        var workout = await _workoutService.GetByIdAsync(id, userId);

        if (workout == null)
        {
            return NotFound();
        }

        return View(workout);
    }

    // ──────────────────────────────────────────────
    //  Delete
    // ──────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = CurrentUserId;
        var workout = await _workoutService.GetByIdAsync(id, userId);

        if (workout == null)
        {
            return NotFound();
        }

        return View(workout);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("DeletePost")]
    public async Task<IActionResult> DeletePost(int id)
    {
        var userId = CurrentUserId;
        var deleted = await _workoutService.DeleteAsync(id, userId);

        if (!deleted)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Workout deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    // ──────────────────────────────────────────────
    //  CalendarData – JSON for FullCalendar
    // ──────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> CalendarData(int year, int month, [FromServices] Data.AppDbContext db)
    {
        var userId = CurrentUserId;
        var workouts = await _workoutService.GetByMonthAsync(userId, year, month);

        var events = workouts.Select(w => (object)new
        {
            id = "w_" + w.Id.ToString(),
            title = $"{w.WorkoutType}{(w.DistanceKm.HasValue ? $" – {w.DistanceKm.Value:F1} km" : "")}",
            start = w.WorkoutDate.ToString("yyyy-MM-dd"),
            allDay = true,
            color = GetWorkoutColor(w.WorkoutType),
            url = Url.Action(nameof(Details), new { id = w.Id }),
            extendedProps = new
            {
                type = w.WorkoutType.ToString(),
                distanceKm = w.DistanceKm,
                caloriesBurned = w.CaloriesBurned,
                durationMinutes = w.DurationMinutes,
                notes = w.Notes
            }
        }).ToList();

        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var foodByDate = await db.FoodEntries
            .Where(f => f.UserId == userId && f.Date >= start && f.Date <= end)
            .GroupBy(f => f.Date)
            .Select(g => new { Date = g.Key, TotalCalories = g.Sum(f => f.Calories) })
            .ToListAsync();

        foreach (var food in foodByDate)
        {
            events.Add(new
            {
                id = "f_" + food.Date.ToString("yyyyMMdd"),
                title = $"🍔 Food: {food.TotalCalories} kcal",
                start = food.Date.ToString("yyyy-MM-dd"),
                allDay = true,
                color = "#8b4513", // brown
                url = Url.Action("Details", "Food", new { date = food.Date.ToString("yyyy-MM-dd") }),
                extendedProps = new { type = "Food", caloriesGained = food.TotalCalories }
            });
        }

        var weightsByDate = await db.BodyWeightEntries
            .Where(w => w.UserId == userId && w.Date >= start && w.Date <= end)
            .ToListAsync();

        foreach (var weight in weightsByDate)
        {
            events.Add(new
            {
                id = "wt_" + weight.Id.ToString(),
                title = $"⚖️ {weight.WeightKg} kg",
                start = weight.Date.ToString("yyyy-MM-dd"),
                allDay = true,
                color = "#6c757d", // secondary gray
                url = Url.Action("Details", "BodyWeight", new { id = weight.Id }),
                extendedProps = new { type = "Weight", weightKg = weight.WeightKg }
            });
        }

        var dimensionsByDate = await db.BodyDimensionEntries
            .Where(d => d.UserId == userId && d.Date >= start && d.Date <= end)
            .ToListAsync();

        foreach (var dim in dimensionsByDate)
        {
            events.Add(new
            {
                id = "dim_" + dim.Id.ToString(),
                title = $"📏 Dimensions",
                start = dim.Date.ToString("yyyy-MM-dd"),
                allDay = true,
                color = "#0284c7", // light blue
                url = Url.Action("Details", "BodyDimension", new { id = dim.Id }),
                extendedProps = new { type = "Dimensions" }
            });
        }

        return Json(events);
    }

    // ──────────────────────────────────────────────
    //  CSV Export
    // ──────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> ExportCsv()
    {
        var userId = CurrentUserId;
        var workouts = await _workoutService.GetAllAsync(userId);

        using var stream = new MemoryStream();
        using var writer = new StreamWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);

        // Header
        writer.WriteLine("Date,Type,Distance (km),Calories Burned,Duration (min),Notes");

        foreach (var w in workouts)
        {
            var date = w.WorkoutDate.ToString("yyyy-MM-dd");
            var type = w.WorkoutType.ToString();
            var dist = w.DistanceKm.HasValue ? w.DistanceKm.Value.ToString("0.##") : "";
            var cal  = w.CaloriesBurned.HasValue ? w.CaloriesBurned.Value.ToString() : "";
            var dur  = w.DurationMinutes.HasValue ? w.DurationMinutes.Value.ToString() : "";
            var notes = EscapeCsvField(w.Notes ?? "");

            writer.WriteLine($"{date},{type},{dist},{cal},{dur},{notes}");
        }

        writer.Flush();
        stream.Position = 0;

        var filename = $"workouts_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
        return File(stream, "text/csv", filename);
    }

    // ──────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────
    private static string EscapeCsvField(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }
    private static string GetWorkoutColor(WorkoutType type) => type switch
    {
        WorkoutType.Running  => "#28a745",  // Green
        WorkoutType.Cycling  => "#007bff",  // Blue
        WorkoutType.Swimming => "#17a2b8",  // Cyan
        WorkoutType.Gym      => "#dc3545",  // Red
        WorkoutType.Yoga     => "#6f42c1",  // Purple
        WorkoutType.HIIT     => "#fd7e14",  // Orange
        _                    => "#6c757d"   // Gray
    };
}
