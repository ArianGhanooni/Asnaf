using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;

public sealed class ResolveMissionCommandValidator : AbstractValidator<ResolveMissionCommand>
{
    public ResolveMissionCommandValidator()
    {
        RuleFor(x => x.MissionId)
            .NotEmpty().WithMessage("شناسه ماموریت الزامی است.");

        RuleFor(x => x.Payload).NotNull().WithMessage("اطلاعات حل‌وفصل و پرداخت ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.ResolutionType)
                .NotEmpty().WithMessage("نوع حل‌وفصل (dismissal یا unseal) الزامی است.")
                .Must(t => t == "dismissal" || t == "unseal")
                .WithMessage("نوع حل‌وفصل باید dismissal یا unseal باشد.");

            RuleFor(x => x.Payload.PaymentCode)
                .NotEmpty().WithMessage("شناسه یا کد پیگیری فیش پرداخت جریمه الزامی است.")
                .MaximumLength(100).WithMessage("شناسه پرداخت نمی‌تواند بیش از ۱۰۰ کاراکتر باشد.");
        });
    }
}

