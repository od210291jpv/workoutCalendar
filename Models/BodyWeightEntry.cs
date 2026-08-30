using System.ComponentModel.DataAnnotations;

namespace WorkoutCalendar.Models;

/// <summary>
/// A single logged body weight entry.
/// </summary>
public class BodyWeightEntry
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }

    [Required]
    [Display(Name = "Date")]
    [WorkoutCalendar.Attributes.PastOrToday]
    public DateTime Date { get; set; }

    [Required]
    [Display(Name = "Weight (kg)")]
    [Range(10, 500, ErrorMessage = "Weight must be between 10 and 500 kg.")]
    public double WeightKg { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
