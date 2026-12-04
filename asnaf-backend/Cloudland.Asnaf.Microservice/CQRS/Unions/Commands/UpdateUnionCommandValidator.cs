using Cloudland.APM.ShareObjects.Common;
using FluentValidation;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Commands;

public sealed class UpdateUnionCommandValidator : AbstractValidator<UpdateUnionCommand>
{
    public UpdateUnionCommandValidator()
    {
        RuleFor(x => x.Union).NotNull().WithMessage("اطلاعات ویرایش اتحادیه ارسال نشده است.");

        When(x => x.Union != null, () =>
        {
            RuleFor(x => x.Union.Id)
                .NotEmpty().WithMessage("شناسه اتحادیه الزامی است.");

            RuleFor(x => x.Union.OfficialName)
                .NotEmpty().WithMessage("نام رسمی اتحادیه الزامی است.")
                .MaximumLength(200).WithMessage("نام رسمی اتحادیه نباید بیشتر از ۲۰۰ کاراکتر باشد.");

            RuleFor(x => x.Union.UnionCategoryConstantId)
                .NotEmpty().WithMessage("انتخاب رسته اتحادیه الزامی است.");

            RuleFor(x => x.Union.PresidentName)
                .NotEmpty().WithMessage("نام رئیس اتحادیه الزامی است.")
                .MaximumLength(100).WithMessage("نام رئیس اتحادیه نباید بیشتر از ۱۰۰ کاراکتر باشد.");

            RuleFor(x => x.Union.PhoneNumber)
                .NotEmpty().WithMessage("شماره تماس دفتر اتحادیه الزامی است.")
                .Must(p => p.IsValidIranianPhone()).WithMessage("شماره تماس واردشده معتبر نیست (فرمت صحیح ۱۱ رقمی مانند 06132214510 یا شماره همراه است).");

            RuleFor(x => x.Union.Address)
                .MaximumLength(500).WithMessage("نشانی نباید بیشتر از ۵۰۰ کاراکتر باشد.");
        });
    }
}

