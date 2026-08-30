namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// High-level summary for the current month.
/// </summary>
public class DashboardSummaryDto
{
    public int TotalWorkouts { get; set; }
    public double TotalDistanceKm { get; set; }
    public int TotalCaloriesBurned { get; set; }
    public int TotalCaloriesGained { get; set; }
    public int NetCalories => TotalCaloriesGained - TotalCaloriesBurned;
    public double AvgDurationMinutes { get; set; }
    public double? CurrentWeightKg { get; set; }
}
