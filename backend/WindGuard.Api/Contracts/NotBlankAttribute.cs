using System.ComponentModel.DataAnnotations;

namespace WindGuard.Api.Contracts;

/// <summary>Rejects text that only contains spaces or line breaks.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotBlankAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        return value is string text && !string.IsNullOrWhiteSpace(text)
            ? ValidationResult.Success
            : new ValidationResult($"{context.DisplayName} negali būti tuščias.");
    }
}
