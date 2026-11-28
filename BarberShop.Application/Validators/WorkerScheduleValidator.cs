using BarberShop.Application.DTOs;
using FluentValidation;

namespace BarberShop.Application.Validators;

/// <summary>
/// A worker's per-weekday override of the shop's hours. Same shape and the
/// same rules as BusinessScheduleValidator — the admin worker-schedules page
/// edits one of these per row.
/// </summary>
public class WorkerScheduleValidator : AbstractValidator<WorkerScheduleDTO>
{
    public WorkerScheduleValidator()
    {
        RuleFor(x => x.WorkerId)
            .GreaterThan(0).WithMessage("WorkerId must be greater than 0.");

        RuleFor(x => x.DayOfWeek)
            .IsInEnum().WithMessage("DayOfWeek is invalid.");

        When(x => x.IsOpen, () =>
        {
            RuleFor(x => x.OpenTime)
                .NotNull().WithMessage("OpenTime is required when the day is open.");

            RuleFor(x => x.CloseTime)
                .NotNull().WithMessage("CloseTime is required when the day is open.");

            RuleFor(x => x.CloseTime)
                .GreaterThan(x => x.OpenTime)
                .WithMessage("CloseTime must be after OpenTime.")
                .When(x => x.OpenTime.HasValue && x.CloseTime.HasValue);

            When(x => x.BreakStart.HasValue || x.BreakEnd.HasValue, () =>
            {
                RuleFor(x => x.BreakStart)
                    .NotNull().WithMessage("BreakStart is required when BreakEnd is set.");

                RuleFor(x => x.BreakEnd)
                    .NotNull().WithMessage("BreakEnd is required when BreakStart is set.")
                    .GreaterThan(x => x.BreakStart)
                    .WithMessage("BreakEnd must be after BreakStart.")
                    .When(x => x.BreakStart.HasValue && x.BreakEnd.HasValue);

                RuleFor(x => x.BreakStart)
                    .GreaterThanOrEqualTo(x => x.OpenTime)
                    .WithMessage("BreakStart must be within the open hours.")
                    .When(x => x.BreakStart.HasValue && x.OpenTime.HasValue);

                RuleFor(x => x.BreakEnd)
                    .LessThanOrEqualTo(x => x.CloseTime)
                    .WithMessage("BreakEnd must be within the open hours.")
                    .When(x => x.BreakEnd.HasValue && x.CloseTime.HasValue);
            });
        });
    }
}
