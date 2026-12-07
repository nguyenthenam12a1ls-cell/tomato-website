using FluentValidation;
using Tomato.Application.DTOs.Requests;

namespace Tomato.Application.Validators;

public sealed class CartItemMutationRequestValidator : AbstractValidator<CartItemMutationRequest>
{
    public CartItemMutationRequestValidator()
    {
        RuleFor(x => x.ItemId)
            .GreaterThan(0).WithMessage("ID món ăn phải hợp lệ");
    }
}
