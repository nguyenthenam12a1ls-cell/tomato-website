using FluentValidation;
using Tomato.Application.DTOs.Requests;

namespace Tomato.Application.Validators;

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tên không được để trống")
            .MaximumLength(50).WithMessage("Tên tối đa 50 ký tự");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email không hợp lệ")
            .EmailAddress().WithMessage("Email không hợp lệ");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Mật khẩu phải có ít nhất 8 ký tự")
            .MinimumLength(8).WithMessage("Mật khẩu phải có ít nhất 8 ký tự");
    }
}
