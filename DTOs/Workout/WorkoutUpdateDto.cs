using System.ComponentModel.DataAnnotations;
using WorkoutCalendar.Models.Enums;

namespace WorkoutCalendar.DTOs.Workout;

/// <summary>
/// Input model for updating an existing workout entry.
/// </summary>
public class WorkoutUpdateDto
{
    [Required(ErrorMessage = "Date is required.")]
    [Display(Name = "Date")]
    public DateTime WorkoutDate { get; set; }

    [Required(ErrorMessage = "Type is required.")]
    [Display(Name = "Type")]
    public WorkoutType WorkoutType { get; set; }

    [Range(0, 100000, ErrorMessage = "Distance must be a positive number.")]
    [Display(Name = "Distance (km)")]
    public double? DistanceKm { get; set; }

    [Range(0, 100000, ErrorMessage = "Calories must be a positive number.")]
    [Display(Name = "Calories Burned")]
    public int? CaloriesBurned { get; set; }

    [Range(0, 100000, ErrorMessage = "Duration must be a positive number.")]
    [Display(Name = "Duration (min)")]
    public int? DurationMinutes { get; set; }

    [StringLength(2000, ErrorMessage = "Notes must not exceed 2000 characters.")]
    [Display(Name = "Notes")]
    public string? Notes { get; set; }
}
