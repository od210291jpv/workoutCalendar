using System;
using System.ComponentModel.DataAnnotations;

namespace WorkoutCalendar.Attributes
{
    public class PastOrTodayAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value is DateTime date)
            {
                return date.Date <= DateTime.Today;
            }
            return true;
        }

        public override string FormatErrorMessage(string name)
        {
            return $"{name} cannot be in the future.";
        }
    }
}
