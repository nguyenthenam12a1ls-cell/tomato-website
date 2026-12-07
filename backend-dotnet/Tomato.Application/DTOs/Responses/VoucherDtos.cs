using System.Text.Json.Serialization;
using Tomato.Application.DTOs.Requests;

namespace Tomato.Application.DTOs.Responses;

public sealed record VoucherDto(
    int Id,
    string Code,
    double Discount,
    string DiscountType,
    double MinOrder,
    int MaxUses,
    int UsedCount,
    DateTime ExpiresAt,
    bool IsActive,
    DateTime CreatedAt);

public sealed record ApplyVoucherResponseDto(
    string Code,
    double DiscountPercent,
    double DiscountAmount,
    string Message);
