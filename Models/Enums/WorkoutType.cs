using System.ComponentModel.DataAnnotations;

namespace WorkoutCalendar.Models.Enums;

/// <summary>
/// Supported workout categories.
/// </summary>
public enum WorkoutType
{
    [Display(Name = "Бег")]
    Running = 0,
    [Display(Name = "Велоспорт")]
    Cycling = 1,
    [Display(Name = "Плавание")]
    Swimming = 2,
    [Display(Name = "Тренажерный зал")]
    Gym = 3,
    [Display(Name = "Йога")]
    Yoga = 4,
    [Display(Name = "ВИИТ")]
    HIIT = 5,
    [Display(Name = "Другое")]
    Other = 6
}
