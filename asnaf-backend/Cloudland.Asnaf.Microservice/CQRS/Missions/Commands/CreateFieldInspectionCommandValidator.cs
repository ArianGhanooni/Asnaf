using Cloudland.APM.ShareObjects.Common;
using Cloudland.Asnaf.Microservice.Services;
using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Missions.Commands;

public sealed class CreateFieldInspectionCommandValidator : AbstractValidator<CreateFieldInspectionCommand>
{
    public CreateFieldInspectionCommandValidator(IFuzzyRiskConfigProvider riskConfigProvider)
    {
        RuleFor(x => x.Payload).NotNull().WithMessage("اطلاعات ثبت سرکشی میدانی ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.UnionId)
                .NotEmpty().WithMessage("انتخاب اتحادیه صنفی الزامی است.");

            When(x => !x.Payload.ShopId.HasValue || x.Payload.ShopId == Guid.Empty, () =>
            {
                RuleFor(x => x.Payload.BusinessUnitName)
                    .NotEmpty().WithMessage("نام تابلو واحد صنفی الزامی است.")
                    .MaximumLength(200).WithMessage("نام واحد صنفی نباید بیشتر از ۲۰۰ کاراکتر باشد.");

                RuleFor(x => x.Payload.OperatorFirstName)
                    .NotEmpty().WithMessage("نام متصدی الزامی است.")
                    .MaximumLength(100).WithMessage("نام متصدی نباید بیشتر از ۱۰۰ کاراکتر باشد.");

                RuleFor(x => x.Payload.OperatorLastName)
                    .NotEmpty().WithMessage("نام خانوادگی متصدی الزامی است.")
                    .MaximumLength(100).WithMessage("نام خانوادگی متصدی نباید بیشتر از ۱۰۰ کاراکتر باشد.");

                RuleFor(x => x.Payload)
                    .Must(p => p.Latitude.HasValue && p.Longitude.HasValue &&
                               GeoCoordinateValidator.IsValidCoordinate(p.Latitude.Value, p.Longitude.Value))
                    .WithMessage("ثبت موقعیت جغرافیایی معتبر روی نقشه الزامی است.");
            });

            RuleFor(x => x.Payload.OperatorNationalCode)
                .Must(nc => nc!.IsValidIranianNationalCode())
                .When(x => !string.IsNullOrWhiteSpace(x.Payload.OperatorNationalCode))
                .WithMessage("کد ملی متصدی ۱۰ رقمی معتبر نیست.");

            RuleFor(x => x.Payload.OperatorPhoneNumber)
                .Must(p => p!.IsValidIranianMobile())
                .When(x => !string.IsNullOrWhiteSpace(x.Payload.OperatorPhoneNumber))
                .WithMessage("شماره تماس متصدی معتبر نیست.");

            RuleFor(x => x.Payload.SimbaTrackingCode)
                .MaximumLength(50)
                .When(x => !string.IsNullOrWhiteSpace(x.Payload.SimbaTrackingCode))
                .WithMessage("کد رهگیری سیمبا نباید بیشتر از ۵۰ کاراکتر باشد.");
        });
    }
}
