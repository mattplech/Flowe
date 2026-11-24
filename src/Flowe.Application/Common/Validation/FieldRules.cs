// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using FluentValidation;
using FluentValidation.Results;

namespace Flowe.Application.Common.Validation;

/// <summary>
/// Validators apply the Domain's field rules, so a limit is defined once, on its value object
/// (architecture: Domain model, Limits), and the API reports the rule's own code.
/// </summary>
public static class FieldRules
{
    public static IRuleBuilderOptionsConditions<T, TProperty> Satisfies<T, TProperty>(
        this IRuleBuilder<T, TProperty> rule,
        Func<TProperty, DomainError?> check) =>
        rule.Satisfies((_, value) => check(value));

    /// <summary>For rules that depend on another field, such as a password that must not contain the username.</summary>
    public static IRuleBuilderOptionsConditions<T, TProperty> Satisfies<T, TProperty>(
        this IRuleBuilder<T, TProperty> rule,
        Func<T, TProperty, DomainError?> check) =>
        rule.Custom((value, context) =>
        {
            if (check(context.InstanceToValidate, value) is { } error)
            {
                context.AddFailure(new ValidationFailure(context.PropertyPath, error.Message) { ErrorCode = error.Code });
            }
        });
}
