using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Inspectors.Commands;

public sealed class UpdateInspectorLocationCommandValidator : AbstractValidator<UpdateInspectorLocationCommand>
{
    public UpdateInspectorLocationCommandValidator()
    {
        RuleFor(x => x.Payload).NotNull().WithMessage("اطلاعات موقعیت مکانی ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.Latitude)
                .InclusiveBetween(-90.0, 90.0).WithMessage("عرض جغرافیایی نامعتبر است.");

            RuleFor(x => x.Payload.Longitude)
                .InclusiveBetween(-180.0, 180.0).WithMessage("طول جغرافیایی نامعتبر است.");
        });
    }
}

