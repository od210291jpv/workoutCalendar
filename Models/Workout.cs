using System.ComponentModel.DataAnnotations;
using WorkoutCalendar.Models.Enums;

namespace WorkoutCalendar.Models;

/// <summary>
/// A single logged workout entry.
/// </summary>
public class Workout
{
    public int Id { get; set; }

    /// <summary>
    /// FK to AspNetUsers.Id
    /// </summary>
    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }

    [Required]
    [Display(Name = "Date")]
    public DateTime WorkoutDate { get; set; }

    [Required]
    [Display(Name = "Type")]
    public WorkoutType WorkoutType { get; set; }

    [Display(Name = "Distance (km)")]
    [Range(0, 100000, ErrorMessage = "Distance must be a positive number.")]
    public double? DistanceKm { get; set; }

    [Display(Name = "Calories Burned")]
    [Range(0, 100000, ErrorMessage = "Calories must be a positive number.")]
    public int? CaloriesBurned { get; set; }

    [Display(Name = "Duration (min)")]
    [Range(0, 100000, ErrorMessage = "Duration must be a positive number.")]
    public int? DurationMinutes { get; set; }

    [Display(Name = "Notes")]
    [StringLength(2000)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}
