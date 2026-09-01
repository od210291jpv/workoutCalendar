using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WorkoutCalendar.Data;
using WorkoutCalendar.Models;

namespace WorkoutCalendar.Controllers;

[Authorize]
public class BodyDimensionController : Controller
{
    private readonly AppDbContext _context;

    public BodyDimensionController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var entries = await _context.BodyDimensionEntries
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.Date)
            .ThenByDescending(d => d.CreatedAt)
            .ToListAsync();

        return View(entries);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Date,ChestCm,WaistCm,HipsCm")] BodyDimensionEntry entry)
    {
        ModelState.Remove("UserId");
        ModelState.Remove("User");
        if (ModelState.IsValid)
        {
            entry.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            _context.Add(entry);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        
        // If invalid, just reload index (in real app we'd pass errors)
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var entry = await _context.BodyDimensionEntries.FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);
        if (entry != null)
        {
            _context.BodyDimensionEntries.Remove(entry);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var entry = await _context.BodyDimensionEntries.FirstOrDefaultAsync(d => d.Id == id && d.UserId == userId);
        if (entry == null)
        {
            return NotFound();
        }
        return View(entry);
    }

    [HttpGet]
    public async Task<IActionResult> ChartData()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        // Get last 6 months of data, ordered by date
        var entries = await _context.BodyDimensionEntries
            .Where(d => d.UserId == userId && d.Date >= DateTime.Today.AddMonths(-6))
            .OrderBy(d => d.Date)
            .Select(d => new { 
                date = d.Date.ToString("yyyy-MM-dd"), 
                chest = d.ChestCm,
                waist = d.WaistCm,
                hips = d.HipsCm
            })
            .ToListAsync();
            
        return Json(entries);
    }
}
