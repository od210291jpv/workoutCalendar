using WorkoutCalendar.DTOs.Dashboard;

namespace WorkoutCalendar.Services;

/// <summary>
/// Aggregation and statistics for the personal dashboard.
/// </summary>
public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(string userId, int year, int month);
    Task<List<DailyStatDto>> GetMonthlyStatsAsync(string userId, int year, int month);
    Task<StreakDto> GetStreakAsync(string userId);
    Task<List<TypeBreakdownDto>> GetWorkoutTypeBreakdownAsync(string userId, int year, int month);
    Task<List<RecentWorkoutDto>> GetRecentWorkoutsAsync(string userId, int count = 5);
    Task<List<MonthlyTrendDto>> GetMonthlyTrendAsync(string userId, int year);
    Task<List<AchievementDto>> GetAchievementsAsync(string userId);
    Task<List<RecommendationDto>> GetRecommendationsAsync(string userId);
    Task<ChartDataDto> GetChartDataAsync(string userId, int year, int month);
}
