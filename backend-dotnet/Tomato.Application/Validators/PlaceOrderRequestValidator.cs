using FluentValidation;
using Tomato.Application.DTOs.Requests;

namespace Tomato.Application.Validators;

public sealed class PlaceOrderRequestValidator : AbstractValidator<PlaceOrderRequest>
{
    public PlaceOrderRequestValidator()
    {
        RuleFor(x => x.PaymentMethod)
            .NotEmpty().WithMessage("Vui lòng chọn phương thức thanh toán");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Tổng tiền không hợp lệ");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Giỏ hàng không được để trống");

        RuleFor(x => x.Address).NotNull().WithMessage("Thiếu thông tin giao hàng");

        When(x => x.Address is not null, () =>
        {
            RuleFor(x => x.Address.FirstName).NotEmpty().WithMessage("Thiếu họ");
            RuleFor(x => x.Address.LastName).NotEmpty().WithMessage("Thiếu tên");
            RuleFor(x => x.Address.Email).NotEmpty().EmailAddress().WithMessage("Email không hợp lệ");
            RuleFor(x => x.Address.Street).NotEmpty().WithMessage("Thiếu tên đường");
            RuleFor(x => x.Address.City).NotEmpty().WithMessage("Thiếu tên thành phố");
            RuleFor(x => x.Address.State).NotEmpty().WithMessage("Thiếu state");
            RuleFor(x => x.Address.Zipcode).NotEmpty().WithMessage("Thiếu mã bưu chính");
            RuleFor(x => x.Address.Country).NotEmpty().WithMessage("Thiếu tên địa phương");
            RuleFor(x => x.Address.Phone).NotEmpty().WithMessage("Thiếu số điện thoại");
        });

        RuleFor(x => x.Note).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).MaximumLength(128);
    }
}
