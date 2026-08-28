using WorkoutCalendar.DTOs.Workout;
using WorkoutCalendar.Models;

namespace WorkoutCalendar.Services;

/// <summary>
/// Business logic for workout CRUD operations.
/// </summary>
public interface IWorkoutService
{
    Task<Workout> CreateAsync(WorkoutCreateDto dto, string userId);
    Task<Workout?> UpdateAsync(WorkoutUpdateDto dto, int id, string userId);
    Task<bool> DeleteAsync(int id, string userId);
    Task<Workout?> GetByIdAsync(int id, string userId);
    Task<List<Workout>> GetByDateRangeAsync(string userId, DateTime startDate, DateTime endDate);
    Task<List<Workout>> GetByMonthAsync(string userId, int year, int month);
    Task<List<Workout>> GetAllAsync(string userId);
}
