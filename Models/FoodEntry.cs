using System.ComponentModel.DataAnnotations;

namespace WorkoutCalendar.Models;

/// <summary>
/// A single logged food entry.
/// </summary>
public class FoodEntry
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
    [StringLength(200)]
    [Display(Name = "Food Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Amount (g/ml or servings)")]
    [StringLength(100)]
    public string? Amount { get; set; }

    [Required]
    [Display(Name = "Calories")]
    [Range(0, 100000, ErrorMessage = "Calories must be a positive number.")]
    public int Calories { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
