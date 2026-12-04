using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;

public sealed class AssignRegionalNeighborhoodCommandValidator : AbstractValidator<AssignRegionalNeighborhoodCommand>
{
    public AssignRegionalNeighborhoodCommandValidator()
    {
        RuleFor(x => x.Payload).NotNull().WithMessage("اطلاعات تخصیص منطقه‌ای ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload)
                .Must(p => (p.NeighborhoodConstantId.HasValue && p.NeighborhoodConstantId.Value != Guid.Empty)
                           || (p.NeighborhoodConstantIds != null && p.NeighborhoodConstantIds.Any(id => id != Guid.Empty)))
                .WithMessage("انتخاب حداقل یک محله الزامی است.");

            RuleFor(x => x.Payload)
                .Must(p => (p.InspectorBaseProfileId.HasValue && p.InspectorBaseProfileId.Value != Guid.Empty)
                           || (p.InspectorBaseProfileIds != null && p.InspectorBaseProfileIds.Any(id => id != Guid.Empty)))
                .WithMessage("انتخاب حداقل یک بازرس مسئول الزامی است.");
        });
    }
}
