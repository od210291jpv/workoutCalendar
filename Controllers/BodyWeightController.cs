using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WorkoutCalendar.Data;
using WorkoutCalendar.Models;

namespace WorkoutCalendar.Controllers;

[Authorize]
public class BodyWeightController : Controller
{
    private readonly AppDbContext _context;

    public BodyWeightController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var entries = await _context.BodyWeightEntries
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.Date)
            .Take(50)
            .ToListAsync();
        return View(entries);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Date,WeightKg")] BodyWeightEntry entry)
    {
        ModelState.Remove("UserId");
        ModelState.Remove("User");
        if (ModelState.IsValid)
        {
            entry.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            entry.CreatedAt = DateTime.UtcNow;
            _context.Add(entry);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var entry = await _context.BodyWeightEntries.FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);
        if (entry != null)
        {
            _context.BodyWeightEntries.Remove(entry);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ChartData()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        // Get last 6 months of data, ordered by date
        var entries = await _context.BodyWeightEntries
            .Where(w => w.UserId == userId && w.Date >= DateTime.Today.AddMonths(-6))
            .OrderBy(w => w.Date)
            .Select(w => new { date = w.Date.ToString("yyyy-MM-dd"), weight = w.WeightKg })
            .ToListAsync();
            
        return Json(entries);
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var entry = await _context.BodyWeightEntries.FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);
        if (entry == null)
        {
            return NotFound();
        }
        return View(entry);
    }
}
