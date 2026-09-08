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

        var food = await _db.FoodEntries
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.Date >= start && f.Date <= end)
            .SumAsync(f => f.Calories);

        var latestWeight = await _db.BodyWeightEntries
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.Date)
            .Select(w => (double?)w.WeightKg)
            .FirstOrDefaultAsync();

        return new DashboardSummaryDto
        {
            TotalWorkouts = workouts.Count,
            TotalDistanceKm = Math.Round(workouts.Sum(w => w.DistanceKm ?? 0), 1),
            TotalCaloriesBurned = workouts.Sum(w => w.CaloriesBurned ?? 0),
            TotalCaloriesGained = food,
            AvgDurationMinutes = durationCount > 0 ? Math.Round((double)totalDuration / durationCount, 1) : 0,
            CurrentWeightKg = latestWeight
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

        var food = await _db.FoodEntries
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.Date >= start && f.Date <= end)
            .Select(f => new { f.Date, f.Calories })
            .ToListAsync();

        var weights = await _db.BodyWeightEntries
            .AsNoTracking()
            .Where(w => w.UserId == userId && w.Date >= start && w.Date <= end)
            .Select(w => new { w.Date, w.WeightKg })
            .ToListAsync();

        var result = new List<DailyStatDto>(daysInMonth);
        for (int day = 1; day <= daysInMonth; day++)
        {
            var dayWorkouts = workouts.Where(w => w.WorkoutDate.Day == day).ToList();
            var dayFood = food.Where(f => f.Date.Day == day).Sum(f => f.Calories);
            var dayWeight = weights.Where(w => w.Date.Day == day).OrderByDescending(w => w.Date).Select(w => (double?)w.WeightKg).FirstOrDefault();

            result.Add(new DailyStatDto
            {
                Day = day,
                CaloriesBurned = dayWorkouts.Sum(w => w.CaloriesBurned ?? 0),
                CaloriesGained = dayFood,
                DistanceKm = Math.Round(dayWorkouts.Sum(w => w.DistanceKm ?? 0), 1),
                WorkoutCount = dayWorkouts.Count,
                WeightKg = dayWeight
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
                Title = "Первая тренировка",
                Description = "Выполните свою первую тренировку",
                Unlocked = totalWorkouts >= 1
            },
            new()
            {
                Icon = "🔟",
                Title = "10 тренировок",
                Description = "Выполните 10 тренировок",
                Unlocked = totalWorkouts >= 10
            },
            new()
            {
                Icon = "💯",
                Title = "100 тренировок",
                Description = "Выполните 100 тренировок",
                Unlocked = totalWorkouts >= 100
            },
            new()
            {
                Icon = "🏅",
                Title = "30 дней подряд",
                Description = "Тренируйтесь 30 дней подряд",
                Unlocked = streak.LongestStreak >= 30
            },
            new()
            {
                Icon = "🏃",
                Title = "Клуб 100 км",
                Description = "Пройдите или пробегите 100 км",
                Unlocked = totalKm >= 100
            },
            new()
            {
                Icon = "🔥",
                Title = "10,000 калорий",
                Description = "Сожгите 10,000 калорий за все время",
                Unlocked = totalCalories >= 10000
            }
        };
    }

    // ──────────────────────────────────────────────
    //  Recommendations
    // ──────────────────────────────────────────────
    public async Task<List<RecommendationDto>> GetRecommendationsAsync(string userId)
    {
        var recs = new List<RecommendationDto>();
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return recs;

        var start = DateTime.Today.AddDays(-7);
        var end = DateTime.Today;

        var recentWorkouts = await _db.Workouts.AsNoTracking().Where(w => w.UserId == userId && w.WorkoutDate >= start).ToListAsync();
        var recentFood = await _db.FoodEntries.AsNoTracking().Where(f => f.UserId == userId && f.Date >= start).ToListAsync();
        var recentWeight = await _db.BodyWeightEntries.AsNoTracking().Where(w => w.UserId == userId).OrderByDescending(w => w.Date).FirstOrDefaultAsync();

        var totalBurned = recentWorkouts.Sum(w => w.CaloriesBurned ?? 0);
        var totalGained = recentFood.Sum(f => f.Calories);
        var net = totalGained - totalBurned;

        // General recommendations based on workouts
        if (recentWorkouts.Count == 0)
        {
            recs.Add(new RecommendationDto { Type = "warning", Message = "Вы не записали ни одной тренировки за последние 7 дней. Пора действовать!" });
        }
        else if (recentWorkouts.Count >= 4)
        {
            recs.Add(new RecommendationDto { Type = "success", Message = "Отличная работа! Вы тренируетесь регулярно." });
        }

        // Goal specific logic
        if (user.Goal == UserGoal.WeightLoss)
        {
            if (net > 0)
            {
                recs.Add(new RecommendationDto { Type = "warning", Message = $"У вас профицит калорий (+{net} ккал) за последние 7 дней. Постарайтесь уменьшить потребление пищи или увеличить кардио, чтобы достичь цели по снижению веса." });
            }
            else
            {
                recs.Add(new RecommendationDto { Type = "success", Message = $"У вас дефицит калорий ({net} ккал). Так держать для стабильного снижения веса!" });
            }
        }
        else if (user.Goal == UserGoal.MuscleGain)
        {
            if (net < 0)
            {
                recs.Add(new RecommendationDto { Type = "info", Message = $"У вас дефицит калорий ({net} ккал). Возможно, вам нужен небольшой профицит для оптимизации набора мышечной массы." });
            }
            var gymWorkouts = recentWorkouts.Count(w => w.WorkoutType == WorkoutType.Gym);
            if (gymWorkouts < 2)
            {
                recs.Add(new RecommendationDto { Type = "info", Message = "Старайтесь проводить не менее 2 силовых/тренажерных тренировок в неделю для максимального набора мышечной массы." });
            }
        }

        // Weight tracking
        if (recentWeight == null)
        {
            recs.Add(new RecommendationDto { Type = "info", Message = "Рекомендуем регулярно записывать свой вес для отслеживания прогресса." });
        }
        else if (user.TargetWeightKg.HasValue)
        {
            var diff = Math.Abs(recentWeight.WeightKg - user.TargetWeightKg.Value);
            if (diff <= 0.5)
            {
                recs.Add(new RecommendationDto { Type = "success", Message = $"Вы очень близки к своему целевому весу {user.TargetWeightKg.Value} кг!" });
            }
        }

        if (recs.Count == 0)
        {
            recs.Add(new RecommendationDto { Type = "info", Message = "Продолжайте записывать свое питание и тренировки, чтобы получать персональные рекомендации." });
        }

        return recs;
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
        var tRecs     = GetRecommendationsAsync(userId);

        await Task.WhenAll(tSummary, tDaily, tStreak, tTypes, tRecent, tTrend, tAchieve, tRecs);

        return new ChartDataDto
        {
            Summary = tSummary.Result,
            DailyStats = tDaily.Result,
            Streak = tStreak.Result,
            TypeBreakdown = tTypes.Result,
            RecentWorkouts = tRecent.Result,
            MonthlyTrend = tTrend.Result,
            Achievements = tAchieve.Result,
            Recommendations = tRecs.Result
        };
    }
}
