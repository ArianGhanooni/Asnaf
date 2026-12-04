using Cloudland.APM.ShareObjects.Common;
using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Profile.Commands;

public sealed class UpdateMyProfileCommandValidator : AbstractValidator<UpdateMyProfileCommand>
{
    public UpdateMyProfileCommandValidator()
    {
        RuleFor(x => x.FusionUserId)
            .NotEmpty().WithMessage("شناسه کاربر معتبر نیست.");

        RuleFor(x => x.Payload)
            .NotNull().WithMessage("اطلاعات پروفایل ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload)
                .Must(HasValidNameParts)
                .WithMessage("نام و نام خانوادگی باید به‌صورت کامل (شامل نام و نام خانوادگی) وارد شود.");

            RuleFor(x => x.Payload.NationalCode)
                .NotEmpty().WithMessage("کد ملی الزامی است.")
                .Must(code => code.IsValidIranianNationalCode())
                .WithMessage("کد ملی واردشده ۱۰ رقمی معتبر نیست.");

            RuleFor(x => x.Payload.PhoneNumber)
                .NotEmpty().WithMessage("شماره تلفن همراه الزامی است.")
                .Must(phone => phone.IsValidIranianMobile())
                .WithMessage("شماره تلفن همراه باید ۱۱ رقمی معتبر و با 09 شروع شود.");
        });
    }

    private static bool HasValidNameParts(DTO.UpdateMyProfileDTO payload)
    {
        if (!string.IsNullOrWhiteSpace(payload.FirstName) && !string.IsNullOrWhiteSpace(payload.LastName))
        {
            return payload.FirstName.CleanPersianText().Length <= 100 &&
                   payload.LastName.CleanPersianText().Length <= 100;
        }

        var (firstName, lastName) = payload.FullName.SplitFullName();
        return !string.IsNullOrWhiteSpace(firstName) &&
               !string.IsNullOrWhiteSpace(lastName) &&
               firstName.Length <= 100 &&
               lastName.Length <= 100;
    }
}

