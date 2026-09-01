using System;
using System.ComponentModel.DataAnnotations;

namespace WorkoutCalendar.Models
{
    public class BodyDimensionEntry
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public ApplicationUser User { get; set; } = null!;

        [Required]
        [Display(Name = "Date")]
        [WorkoutCalendar.Attributes.PastOrToday]
        public DateTime Date { get; set; }

        [Display(Name = "Chest (cm)")]
        public double? ChestCm { get; set; }

        [Display(Name = "Waist (cm)")]
        public double? WaistCm { get; set; }

        [Display(Name = "Hips (cm)")]
        public double? HipsCm { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
