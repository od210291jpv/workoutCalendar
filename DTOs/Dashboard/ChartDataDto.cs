namespace WorkoutCalendar.DTOs.Dashboard;

/// <summary>
/// Combined payload returned by /Dashboard/ChartData for the front-end to render all widgets.
/// </summary>
public class ChartDataDto
{
    public DashboardSummaryDto Summary { get; set; } = new();
    public List<DailyStatDto> DailyStats { get; set; } = new();
    public List<TypeBreakdownDto> TypeBreakdown { get; set; } = new();
    public List<MonthlyTrendDto> MonthlyTrend { get; set; } = new();
    public StreakDto Streak { get; set; } = new();
    public List<RecentWorkoutDto> RecentWorkouts { get; set; } = new();
    public List<AchievementDto> Achievements { get; set; } = new();
    public List<RecommendationDto> Recommendations { get; set; } = new();
}
