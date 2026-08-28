namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// Count of workouts per type for a given month.
/// </summary>
public class TypeBreakdownDto
{
    public string Type { get; set; } = string.Empty;
    public int Count { get; set; }
}
