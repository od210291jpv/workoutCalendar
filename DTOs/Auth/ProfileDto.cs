using System.ComponentModel.DataAnnotations;
using WorkoutCalendar.Models.Enums;

namespace WorkoutCalendar.DTOs.Auth;

public class ProfileDto
{
    [Required]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "User Goal")]
    public UserGoal Goal { get; set; } = UserGoal.GeneralFitness;

    [Display(Name = "Target Weight (kg)")]
    public double? TargetWeightKg { get; set; }

    [Display(Name = "AI Host (e.g. 192.168.88.68:8080)")]
    public string? AiHostIp { get; set; }

    [Display(Name = "AI Model")]
    public string? AiModel { get; set; }
}
