using WorkoutCalendar.Models.Enums;

namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// Lightweight projection of a recent workout for the dashboard table.
/// </summary>
public class RecentWorkoutDto
{
    public int Id { get; set; }
    public DateTime WorkoutDate { get; set; }
    public WorkoutType WorkoutType { get; set; }
    public double? DistanceKm { get; set; }
    public int? CaloriesBurned { get; set; }
    public int? DurationMinutes { get; set; }
}
