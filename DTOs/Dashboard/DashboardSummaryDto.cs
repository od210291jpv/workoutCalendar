namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// High-level summary for the current month.
/// </summary>
public class DashboardSummaryDto
{
    public int TotalWorkouts { get; set; }
    public double TotalDistanceKm { get; set; }
    public int TotalCalories { get; set; }
    public double AvgDurationMinutes { get; set; }
}
