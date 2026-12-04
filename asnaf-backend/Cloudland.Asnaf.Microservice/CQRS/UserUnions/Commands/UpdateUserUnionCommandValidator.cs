using Cloudland.APM.ShareObjects.Common;
using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Commands;

public sealed class UpdateUserUnionCommandValidator : AbstractValidator<UpdateUserUnionCommand>
{
    public UpdateUserUnionCommandValidator()
    {
        RuleFor(x => x.Payload).NotNull().WithMessage("اطلاعات ویرایش کاربر اتحادیه ارسال نشده است.");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.Id)
                .NotEmpty().WithMessage("شناسه کاربر اتحادیه الزامی است.");

            RuleFor(x => x.Payload.UnionId)
                .NotEmpty().WithMessage("انتخاب اتحادیه متبوع الزامی است.");

            RuleFor(x => x.Payload.FirstName)
                .NotEmpty().WithMessage("نام کاربر الزامی است.")
                .MaximumLength(100).WithMessage("نام کاربر نباید بیشتر از ۱۰۰ کاراکتر باشد.");

            RuleFor(x => x.Payload.LastName)
                .NotEmpty().WithMessage("نام خانوادگی کاربر الزامی است.")
                .MaximumLength(100).WithMessage("نام خانوادگی نباید بیشتر از ۱۰۰ کاراکتر باشد.");

            RuleFor(x => x.Payload.Username)
                .NotEmpty().WithMessage("نام کاربری الزامی است.")
                .Must(u => u.IsValidUsername()).WithMessage("نام کاربری باید بین ۳ تا ۵۰ کاراکتر و شامل حروف انگلیسی، عدد، نقطه، خط تیره یا زیرخط باشد.");

            RuleFor(x => x.Payload.NationalCode)
                .NotEmpty().WithMessage("کد ملی الزامی است.")
                .Must(nc => nc.IsValidIranianNationalCode()).WithMessage("کد ملی واردشده ۱۰ رقمی معتبر نیست.");

            RuleFor(x => x.Payload.PhoneNumber)
                .NotEmpty().WithMessage("شماره همراه الزامی است.")
                .Must(m => m.IsValidIranianMobile()).WithMessage("شماره همراه باید با فرمت ۱۱ رقمی معتبر مانند 09160000000 باشد.");

            RuleFor(x => x.Payload.Password)
                .MinimumLength(6)
                .When(x => !string.IsNullOrWhiteSpace(x.Payload.Password))
                .WithMessage("کلمه عبور جدید در صورت ورود باید حداقل ۶ کاراکتر باشد.");

            RuleFor(x => x.Payload)
                .Must(p => !string.IsNullOrWhiteSpace(p.RoleKey) || !string.IsNullOrWhiteSpace(p.RoleTitle))
                .WithMessage("انتخاب نوع کاربر در اتحادیه الزامی است.");

            RuleFor(x => x.Payload.RoleKey)
                .Must(k => k.Trim().ToLowerInvariant() is "union" or "inspector")
                .When(x => !string.IsNullOrWhiteSpace(x.Payload.RoleKey))
                .WithMessage("نوع کاربر باید صرفاً کاربر اتحادیه یا بازرس باشد.");
        });
    }
}
