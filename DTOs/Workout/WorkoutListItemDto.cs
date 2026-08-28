using WorkoutCalendar.Models.Enums;

namespace WorkoutCalendar.DTOs.Workout;

/// <summary>
/// Read-only projection of a workout for list/calendar display.
/// </summary>
public class WorkoutListItemDto
{
    public int Id { get; set; }
    public DateTime WorkoutDate { get; set; }
    public WorkoutType WorkoutType { get; set; }
    public double? DistanceKm { get; set; }
    public int? CaloriesBurned { get; set; }
    public int? DurationMinutes { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
