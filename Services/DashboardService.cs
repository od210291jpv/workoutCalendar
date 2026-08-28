using Microsoft.EntityFrameworkCore;
using WorkoutCalendar.Data;
using WorkoutCalendar.DTOs.Dashboard;
using WorkoutCalendar.Models.Enums;

namespace WorkoutCalendar.Services;

/// <summary>
/// EF Core-backed dashboard aggregations.
/// All queries are scoped to <paramref name="userId"/>.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db)
    {
        _db = db;
    }

    // ──────────────────────────────────────────────
    //  Summary (current month)
    // ──────────────────────────────────────────────
    public async Task<DashboardSummaryDto> GetSummaryAsync(string userId, int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var workouts = await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId
                     && w.WorkoutDate >= start
                     && w.WorkoutDate <= end)
            .Select(w => new
            {
                w.DistanceKm,
                w.CaloriesBurned,
                w.DurationMinutes
            })
            .ToListAsync();

        var totalDuration = workouts.Where(w => w.DurationMinutes.HasValue).Sum(w => w.DurationMinutes!.Value);
        var durationCount = workouts.Count(w => w.DurationMinutes.HasValue);

        return new DashboardSummaryDto
        {
            TotalWorkouts = workouts.Count,
            TotalDistanceKm = Math.Round(workouts.Sum(w => w.DistanceKm ?? 0), 1),
            TotalCalories = workouts.Sum(w => w.CaloriesBurned ?? 0),
            AvgDurationMinutes = durationCount > 0 ? Math.Round((double)totalDuration / durationCount, 1) : 0
        };
    }

    // ──────────────────────────────────────────────
    //  Per-day stats for a month
    // ──────────────────────────────────────────────
    public async Task<List<DailyStatDto>> GetMonthlyStatsAsync(string userId, int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var daysInMonth = DateTime.DaysInMonth(year, month);

        var workouts = await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId
                     && w.WorkoutDate >= start
                     && w.WorkoutDate <= end)
            .Select(w => new
            {
                w.WorkoutDate,
                w.CaloriesBurned,
                w.DistanceKm
            })
            .ToListAsync();

        var result = new List<DailyStatDto>(daysInMonth);
        for (int day = 1; day <= daysInMonth; day++)
        {
            var dayWorkouts = workouts.Where(w => w.WorkoutDate.Day == day).ToList();
            result.Add(new DailyStatDto
            {
                Day = day,
                Calories = dayWorkouts.Sum(w => w.CaloriesBurned ?? 0),
                DistanceKm = Math.Round(dayWorkouts.Sum(w => w.DistanceKm ?? 0), 1),
                WorkoutCount = dayWorkouts.Count
            });
        }

        return result;
    }

    // ──────────────────────────────────────────────
    //  Streaks (current & longest)
    // ──────────────────────────────────────────────
    public async Task<StreakDto> GetStreakAsync(string userId)
    {
        var dates = await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => w.WorkoutDate.Date)
            .Distinct()
            .ToListAsync();

        if (dates.Count == 0)
        {
            return new StreakDto { CurrentStreak = 0, LongestStreak = 0 };
        }

        var sorted = dates.OrderBy(d => d).ToList();
        var dateSet = new HashSet<DateTime>(sorted);

        // ── Longest streak ──
        int longest = 1;
        int currentRun = 1;
        for (int i = 1; i < sorted.Count; i++)
        {
            if (sorted[i] - sorted[i - 1] == TimeSpan.FromDays(1))
            {
                currentRun++;
                if (currentRun > longest) longest = currentRun;
            }
            else
            {
                currentRun = 1;
            }
        }

        // ── Current streak (counting back from today) ──
        int currentStreak = 0;
        var today = DateTime.Today;
        var cursor = today;

        // If no workout today, start from yesterday
        if (!dateSet.Contains(cursor))
        {
            cursor = cursor.AddDays(-1);
        }

        while (dateSet.Contains(cursor))
        {
            currentStreak++;
            cursor = cursor.AddDays(-1);
        }

        return new StreakDto
        {
            CurrentStreak = currentStreak,
            LongestStreak = longest
        };
    }

    // ──────────────────────────────────────────────
    //  Type breakdown for a month
    // ──────────────────────────────────────────────
    public async Task<List<TypeBreakdownDto>> GetWorkoutTypeBreakdownAsync(string userId, int year, int month)
    {
        var start = new DateTime(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var grouped = await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId
                     && w.WorkoutDate >= start
                     && w.WorkoutDate <= end)
            .GroupBy(w => w.WorkoutType)
            .Select(g => new TypeBreakdownDto
            {
                Type = g.Key.ToString(),
                Count = g.Count()
            })
            .ToListAsync();

        // Ensure all 7 types are present (fill zeros)
        var allTypes = Enum.GetValues<WorkoutType>();
        var existing = grouped.ToDictionary(g => g.Type);

        var result = new List<TypeBreakdownDto>();
        foreach (var t in allTypes)
        {
            var key = t.ToString();
            result.Add(existing.TryGetValue(key, out var item)
                ? item
                : new TypeBreakdownDto { Type = key, Count = 0 });
        }

        return result;
    }

    // ──────────────────────────────────────────────
    //  Recent workouts
    // ──────────────────────────────────────────────
    public async Task<List<RecentWorkoutDto>> GetRecentWorkoutsAsync(string userId, int count = 5)
    {
        return await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.WorkoutDate)
            .ThenByDescending(w => w.CreatedAt)
            .Take(count)
            .Select(w => new RecentWorkoutDto
            {
                Id = w.Id,
                WorkoutDate = w.WorkoutDate,
                WorkoutType = w.WorkoutType,
                DistanceKm = w.DistanceKm,
                CaloriesBurned = w.CaloriesBurned,
                DurationMinutes = w.DurationMinutes
            })
            .ToListAsync();
    }

    // ──────────────────────────────────────────────
    //  12-month trend
    // ──────────────────────────────────────────────
    public async Task<List<MonthlyTrendDto>> GetMonthlyTrendAsync(string userId, int year)
    {
        var start = new DateTime(year, 1, 1);
        var end = new DateTime(year + 1, 1, 1).AddDays(-1);

        var workouts = await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId
                     && w.WorkoutDate >= start
                     && w.WorkoutDate <= end)
            .Select(w => new
            {
                w.WorkoutDate,
                w.DistanceKm
            })
            .ToListAsync();

        var result = new List<MonthlyTrendDto>(12);
        for (int m = 1; m <= 12; m++)
        {
            var monthWorkouts = workouts.Where(w => w.WorkoutDate.Month == m).ToList();
            result.Add(new MonthlyTrendDto
            {
                Month = m,
                DistanceKm = Math.Round(monthWorkouts.Sum(w => w.DistanceKm ?? 0), 1),
                WorkoutCount = monthWorkouts.Count
            });
        }

        return result;
    }

    // ──────────────────────────────────────────────
    //  Achievements
    // ──────────────────────────────────────────────
    public async Task<List<AchievementDto>> GetAchievementsAsync(string userId)
    {
        // Fetch all aggregate values in one query
        var stats = await _db.Workouts
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => new
            {
                w.DistanceKm,
                w.CaloriesBurned
            })
            .ToListAsync();

        var totalWorkouts = stats.Count;
        var totalKm = stats.Sum(w => w.DistanceKm ?? 0);
        var totalCalories = stats.Sum(w => w.CaloriesBurned ?? 0);

        var streak = await GetStreakAsync(userId);

        return new List<AchievementDto>
        {
            new()
            {
                Icon = "🥇",
                Title = "First Workout",
                Description = "Complete your first workout",
                Unlocked = totalWorkouts >= 1
            },
            new()
            {
                Icon = "🔟",
                Title = "10 Workouts",
                Description = "Complete 10 workouts",
                Unlocked = totalWorkouts >= 10
            },
            new()
            {
                Icon = "💯",
                Title = "100 Workouts",
                Description = "Complete 100 workouts",
                Unlocked = totalWorkouts >= 100
            },
            new()
            {
                Icon = "🏅",
                Title = "30-Day Streak",
                Description = "Work out 30 days in a row",
                Unlocked = streak.LongestStreak >= 30
            },
            new()
            {
                Icon = "🏃",
                Title = "100 km Club",
                Description = "Cover 100 km total distance",
                Unlocked = totalKm >= 100
            },
            new()
            {
                Icon = "🔥",
                Title = "10,000 Calories",
                Description = "Burn 10,000 calories total",
                Unlocked = totalCalories >= 10000
            }
        };
    }

    // ──────────────────────────────────────────────
    //  Combined chart data
    // ──────────────────────────────────────────────
    public async Task<ChartDataDto> GetChartDataAsync(string userId, int year, int month)
    {
        var tSummary  = GetSummaryAsync(userId, year, month);
        var tDaily    = GetMonthlyStatsAsync(userId, year, month);
        var tStreak   = GetStreakAsync(userId);
        var tTypes    = GetWorkoutTypeBreakdownAsync(userId, year, month);
        var tRecent   = GetRecentWorkoutsAsync(userId, 5);
        var tTrend    = GetMonthlyTrendAsync(userId, year);
        var tAchieve  = GetAchievementsAsync(userId);

        await Task.WhenAll(tSummary, tDaily, tStreak, tTypes, tRecent, tTrend, tAchieve);

        return new ChartDataDto
        {
            Summary = tSummary.Result,
            DailyStats = tDaily.Result,
            Streak = tStreak.Result,
            TypeBreakdown = tTypes.Result,
            RecentWorkouts = tRecent.Result,
            MonthlyTrend = tTrend.Result,
            Achievements = tAchieve.Result
        };
    }
}
