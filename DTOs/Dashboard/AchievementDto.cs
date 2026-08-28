namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// A single achievement badge.
/// </summary>
public class AchievementDto
{
    public string Icon { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Unlocked { get; set; }
}
