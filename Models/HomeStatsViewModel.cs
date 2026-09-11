namespace WorkoutCalendar.Models;

/// <summary>
/// Aggregated platform-wide stats shown on the public home page.
/// </summary>
public class HomeStatsViewModel
{
    public int TotalUsers { get; set; }
    public double TotalKilometers { get; set; }
    public int TotalWorkouts { get; set; }
    public long TotalCalories { get; set; }
}
