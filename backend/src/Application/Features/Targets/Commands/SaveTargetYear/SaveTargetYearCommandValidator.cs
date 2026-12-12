using Application.Features.Targets.Constants;
using Domain.ValueObjects;
using FluentValidation;

namespace Application.Features.Targets.Commands.SaveTargetYear;

/// <summary>
/// The value rules (spec 0002 R4) — the screen checks the text format first; this is the server's
/// own check of the number. Fiscal-year membership needs the organization: the handler checks it.
/// </summary>
public class SaveTargetYearCommandValidator : AbstractValidator<SaveTargetYearCommand>
{
    public SaveTargetYearCommandValidator()
    {
        RuleFor(c => c.Version).NotNull().WithMessage(TargetsMessages.VersionRequired).GreaterThanOrEqualTo(0);
        RuleFor(c => c.Months).NotNull().Must(m => m.Count <= 12);
        RuleFor(c => c.Quarters).NotNull().Must(q => q.Count <= 4);
        RuleForEach(c => c.Months)
            .ChildRules(month =>
                month
                    .RuleFor(m => m.Amount)
                    .Must(a => a is null || TargetAmount.IsValid(a.Value))
                    .WithMessage(TargetsMessages.AmountRule)
            );
        RuleForEach(c => c.Quarters)
            .ChildRules(quarter =>
            {
                quarter.RuleFor(q => q.Quarter).InclusiveBetween(1, 4).WithMessage(TargetsMessages.QuarterRange);
                quarter
                    .RuleFor(q => q.Amount)
                    .Must(a => a is null || TargetAmount.IsValid(a.Value))
                    .WithMessage(TargetsMessages.AmountRule);
            });
    }
}
