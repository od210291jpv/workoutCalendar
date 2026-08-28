using Microsoft.EntityFrameworkCore;
using WorkoutCalendar.Data;
using WorkoutCalendar.DTOs.Workout;
using WorkoutCalendar.Models;

namespace WorkoutCalendar.Services;

/// <summary>
/// EF Core-backed implementation of <see cref="IWorkoutService"/>.
/// All methods enforce ownership by filtering on <paramref name="userId"/>.
/// </summary>
public class WorkoutService : IWorkoutService
{
    private readonly AppDbContext _db;

    public WorkoutService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<Workout> CreateAsync(WorkoutCreateDto dto, string userId)
    {
        var workout = new Workout
        {
            UserId = userId,
            WorkoutDate = dto.WorkoutDate.Date,
            WorkoutType = dto.WorkoutType,
            DistanceKm = dto.DistanceKm,
            CaloriesBurned = dto.CaloriesBurned,
            DurationMinutes = dto.DurationMinutes,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        _db.Workouts.Add(workout);
        await _db.SaveChangesAsync();
        return workout;
    }

    /// <inheritdoc />
    public async Task<Workout?> UpdateAsync(WorkoutUpdateDto dto, int id, string userId)
    {
        var workout = await _db.Workouts
            .FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);

        if (workout == null)
        {
            return null;
        }

        workout.WorkoutDate = dto.WorkoutDate.Date;
        workout.WorkoutType = dto.WorkoutType;
        workout.DistanceKm = dto.DistanceKm;
        workout.CaloriesBurned = dto.CaloriesBurned;
        workout.DurationMinutes = dto.DurationMinutes;
        workout.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        workout.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return workout;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var workout = await _db.Workouts
            .FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);

        if (workout == null)
        {
            return false;
        }

        _db.Workouts.Remove(workout);
        await _db.SaveChangesAsync();
        return true;
    }

    /// <inheritdoc />
    public async Task<Workout?> GetByIdAsync(int id, string userId)
    {
        return await _db.Workouts
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == id && w.UserId == userId);
    }

    /// <inheritdoc />
    public async Task<List<Workout>> GetByDateRangeAsync(string userId, DateTime startDate, DateTime endDate)
    {
        return await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId
                     && w.WorkoutDate >= startDate.Date
                     && w.WorkoutDate <= endDate.Date)
            .OrderBy(w => w.WorkoutDate)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<List<Workout>> GetByMonthAsync(string userId, int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        return await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId
                     && w.WorkoutDate >= start
                     && w.WorkoutDate <= end)
            .OrderBy(w => w.WorkoutDate)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<List<Workout>> GetAllAsync(string userId)
    {
        return await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderBy(w => w.WorkoutDate)
            .ThenBy(w => w.CreatedAt)
            .ToListAsync();
    }
}
