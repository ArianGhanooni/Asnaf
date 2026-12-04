using Cloudland.APM.ShareObjects.Common;
using Cloudland.Asnaf.Microservice.Services;
using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Commands;

public sealed class UpdateShopCommandValidator : AbstractValidator<UpdateShopCommand>
{
    public UpdateShopCommandValidator(IFuzzyRiskConfigProvider riskConfigProvider)
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("شناسه واحد صنفی الزامی است.");
        RuleFor(x => x.Payload).NotNull().WithMessage("اطلاعات ویرایش واحد صنفی ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.UnionId)
                .NotEmpty().WithMessage("انتخاب اتحادیه صنفی الزامی است.");

            RuleFor(x => x.Payload.BusinessUnitName)
                .NotEmpty().WithMessage("نام واحد صنفی الزامی است.")
                .MaximumLength(200).WithMessage("نام واحد صنفی نباید بیشتر از ۲۰۰ کاراکتر باشد.");

            RuleFor(x => x.Payload.OperatorFirstName)
                .NotEmpty().WithMessage("نام متصدی الزامی است.")
                .MaximumLength(100).WithMessage("نام متصدی نباید بیشتر از ۱۰۰ کاراکتر باشد.");

            RuleFor(x => x.Payload.OperatorLastName)
                .NotEmpty().WithMessage("نام خانوادگی متصدی الزامی است.")
                .MaximumLength(100).WithMessage("نام خانوادگی متصدی نباید بیشتر از ۱۰۰ کاراکتر باشد.");

            RuleFor(x => x.Payload.OperatorNationalCode)
                .Must(nc => nc!.IsValidIranianNationalCode())
                .When(x => !string.IsNullOrWhiteSpace(x.Payload.OperatorNationalCode))
                .WithMessage("کد ملی متصدی معتبر نیست.");

            RuleFor(x => x.Payload.OperatorPhoneNumber)
                .Must(p => p!.IsValidIranianMobile())
                .When(x => !string.IsNullOrWhiteSpace(x.Payload.OperatorPhoneNumber))
                .WithMessage("شماره تماس متصدی معتبر نیست.");

            RuleFor(x => x.Payload)
                .Must(p => GeoCoordinateValidator.IsValidCoordinate(p.Latitude, p.Longitude))
                .WithMessage("مختصات جغرافیایی واحد صنفی معتبر نیست.");

            RuleFor(x => x.Payload.SimbaTrackingCode)
                .MaximumLength(50)
                .When(x => !string.IsNullOrWhiteSpace(x.Payload.SimbaTrackingCode))
                .WithMessage("کد رهگیری سیمبا نباید بیشتر از ۵۰ کاراکتر باشد.");
        });
    }
}
