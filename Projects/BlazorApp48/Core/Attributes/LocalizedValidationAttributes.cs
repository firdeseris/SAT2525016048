using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Localization;
using Resources;

namespace Attributes;

public abstract class LocalizedValidationAttribute(string key) : ValidationAttribute
{
    protected ValidationResult Failure(ValidationContext context)
    {
        var localizer = context.GetService(typeof(IStringLocalizer<ResourceX>)) as IStringLocalizer;
        var message = localizer?[key].Value ?? key;
        return new ValidationResult(message, context.MemberName is null ? null : [context.MemberName]);
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class LocalizedRequiredAttribute(string key) : LocalizedValidationAttribute(key)
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        value is string text ? (string.IsNullOrWhiteSpace(text) ? Failure(validationContext) : ValidationResult.Success)
        : value is null ? Failure(validationContext) : ValidationResult.Success;
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class LocalizedStringLengthAttribute(int maximumLength, int minimumLength, string key)
    : LocalizedValidationAttribute(key)
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string text || text.Length >= minimumLength && text.Length <= maximumLength)
            return ValidationResult.Success;
        return Failure(validationContext);
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class LocalizedEmailAddressAttribute(string key) : LocalizedValidationAttribute(key)
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        value is null or "" || new EmailAddressAttribute().IsValid(value)
            ? ValidationResult.Success
            : Failure(validationContext);
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class LocalizedPhoneAttribute(string key) : LocalizedValidationAttribute(key)
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext) =>
        value is null or "" || new PhoneAttribute().IsValid(value)
            ? ValidationResult.Success
            : Failure(validationContext);
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class LocalizedCompareAttribute(string otherProperty, string key) : LocalizedValidationAttribute(key)
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var otherValue = validationContext.ObjectType.GetProperty(otherProperty)?.GetValue(validationContext.ObjectInstance);
        return Equals(value, otherValue) ? ValidationResult.Success : Failure(validationContext);
    }
}
