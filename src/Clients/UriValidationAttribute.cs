using System.ComponentModel.DataAnnotations;

namespace Herkules.Sdk;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
public class UriValidationAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string uriString && Uri.TryCreate(uriString, UriKind.Absolute, out _))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult($"The {validationContext.DisplayName} field is not a valid absolute URI.");
    }
}