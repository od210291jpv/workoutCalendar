namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// A single recommendation for the user.
/// </summary>
public class RecommendationDto
{
    public string Type { get; set; } = string.Empty; // e.g., "info", "warning", "success"
    public string Message { get; set; } = string.Empty;
}
