using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WorkoutCalendar.Data;
using WorkoutCalendar.Models;

namespace WorkoutCalendar.Controllers;

[Authorize]
public class FoodController : Controller
{
    private readonly AppDbContext _context;

    public FoodController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var entries = await _context.FoodEntries
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.Date)
            .Take(50)
            .ToListAsync();
        return View(entries);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Date,Name,Amount,Calories")] FoodEntry entry)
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
        var entry = await _context.FoodEntries.FirstOrDefaultAsync(f => f.Id == id && f.UserId == userId);
        if (entry != null)
        {
            _context.FoodEntries.Remove(entry);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(DateTime date)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var entries = await _context.FoodEntries
            .Where(f => f.UserId == userId && f.Date.Date == date.Date)
            .OrderBy(f => f.CreatedAt)
            .ToListAsync();
            
        ViewBag.Date = date;
        return View(entries);
    }
}
