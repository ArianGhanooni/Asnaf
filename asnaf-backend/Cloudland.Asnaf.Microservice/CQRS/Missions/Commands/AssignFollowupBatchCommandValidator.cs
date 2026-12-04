using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;

public sealed class AssignFollowupBatchCommandValidator : AbstractValidator<AssignFollowupBatchCommand>
{
    public AssignFollowupBatchCommandValidator()
    {
        RuleFor(x => x.Payload).NotNull().WithMessage("اطلاعات تخصیص گروهی ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.InspectorBaseProfileId)
                .NotEmpty().WithMessage("انتخاب بازرس الزامی است.");

            RuleFor(x => x.Payload.ActionType)
                .NotEmpty().WithMessage("نوع اقدام الزامی است.")
                .Must(a => a == "warning_72h" || a == "seal_execution")
                .WithMessage("نوع اقدام باید warning_72h یا seal_execution باشد.");

            RuleFor(x => x.Payload.ShopIds)
                .NotNull().WithMessage("لیست واحدهای صنفی ارسال نشده است.")
                .Must(ids => ids.Count > 0).WithMessage("حداقل یک واحد صنفی باید انتخاب شود.");
        });
    }
}

