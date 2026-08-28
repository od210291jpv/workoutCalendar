namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// Consecutive-day workout streak information.
/// </summary>
public class StreakDto
{
    public int CurrentStreak { get; set; }
    public int LongestStreak { get; set; }
}
