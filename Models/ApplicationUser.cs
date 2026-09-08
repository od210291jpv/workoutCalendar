using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using WorkoutCalendar.Models.Enums;

namespace WorkoutCalendar.Models;

/// <summary>
/// Application user extending ASP.NET Core Identity.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [Display(Name = "Full Name")]
    public string? FullName { get; set; }
    
    [Display(Name = "User Goal")]
    public UserGoal Goal { get; set; } = UserGoal.GeneralFitness;

    [Display(Name = "Target Weight (kg)")]
    public double? TargetWeightKg { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "AI Host IP")]
    public string? AiHostIp { get; set; }

    [Display(Name = "AI Model")]
    public string? AiModel { get; set; }
}
