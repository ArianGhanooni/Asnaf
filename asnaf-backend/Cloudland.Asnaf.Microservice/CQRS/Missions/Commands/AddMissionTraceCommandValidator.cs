using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;

public sealed class AddMissionTraceCommandValidator : AbstractValidator<AddMissionTraceCommand>
{
    private static readonly HashSet<string> AllowedStatuses =
    [
        "new_inspection",
        "field_inspection",
        "regional_assigned",
        "warning_72h",
        "warning_1",
        "amaken_secondary",
        "warning_2",
        "seal_requested",
        "seal_ordered",
        "readySeal",
        "sealed",
        "dismissed",
        "unsealed",
        "vacated",
        "licensed",
        "completed"
    ];

    public AddMissionTraceCommandValidator()
    {
        RuleFor(x => x.MissionId).NotEmpty().WithMessage("شناسه ماموریت الزامی است.");
        RuleFor(x => x.Payload).NotNull().WithMessage("اطلاعات گام فرآیند ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.MissionStatus)
                .NotEmpty().WithMessage("وضعیت مرحله فرآیند الزامی است.")
                .Must(s => AllowedStatuses.Contains(s.Trim()))
                .WithMessage("وضعیت انتخاب‌شده برای مرحله فرآیند معتبر نیست.");
        });
    }
}
