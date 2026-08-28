namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// One month's aggregate for the 12-month trend chart.
/// </summary>
public class MonthlyTrendDto
{
    public int Month { get; set; }
    public double DistanceKm { get; set; }
    public int WorkoutCount { get; set; }
}
