namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// Per-day aggregated stats for a given month (used by the daily-calories line chart).
/// </summary>
public class DailyStatDto
{
    public int Day { get; set; }
    public int CaloriesBurned { get; set; }
    public int CaloriesGained { get; set; }
    public double DistanceKm { get; set; }
    public int WorkoutCount { get; set; }
    public double? WeightKg { get; set; }
}
