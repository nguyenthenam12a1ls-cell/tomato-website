using FluentValidation;
using Tomato.Application.DTOs.Requests;

namespace Tomato.Application.Validators;

public sealed class AddFoodRequestValidator : AbstractValidator<AddFoodRequest>
{
    public AddFoodRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên không được rỗng")
            .MaximumLength(100).WithMessage("Tên tối đa 100 ký tự");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Mô tả không được rỗng");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Giá phải là số dương");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Danh mục không được rỗng");
    }
}
