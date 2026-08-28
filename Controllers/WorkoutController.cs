using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutCalendar.DTOs.Workout;
using WorkoutCalendar.Models.Enums;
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
    public async Task<IActionResult> CalendarData(int year, int month)
    {
        var userId = CurrentUserId;
        var workouts = await _workoutService.GetByMonthAsync(userId, year, month);

        var events = workouts.Select(w => new
        {
            id = w.Id.ToString(),
            title = $"{w.WorkoutType}{(w.DistanceKm.HasValue ? $" – {w.DistanceKm.Value:F1} km" : "")}",
            start = w.WorkoutDate.ToString("yyyy-MM-dd"),
            // FullCalendar v6: 'end' is exclusive for all-day events.
            // Omitting it makes the event a single-day event (correct behavior).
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

        return Json(events);
    }

    // ──────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────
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
