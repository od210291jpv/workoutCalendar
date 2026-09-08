using System.ComponentModel.DataAnnotations;

namespace WorkoutCalendar.Models.Enums;

public enum UserGoal
{
    [Display(Name = "Общий фитнес")]
    GeneralFitness,
    [Display(Name = "Снижение веса")]
    WeightLoss,
    [Display(Name = "Поддержание формы")]
    Maintenance,
    [Display(Name = "Набор массы")]
    MuscleGain
}
