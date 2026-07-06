import { voucherService } from "../services/voucherService.js";
import { sendSuccess } from "../utils/response.js";
import asyncHandler from "../utils/asyncHandler.js";
import AppError from "../utils/AppError.js";
import { prisma } from "../config/prisma.js";

const addVoucher = asyncHandler(async (req, res) => {
    const { code, discount, discountType, minOrder, maxUses, expiresAt } = req.body;
    const voucher = await prisma.voucher.create({
        data: {
            code: code.toUpperCase(),
            discount: Number(discount),
            discountType: discountType,
            minOrder: Number(minOrder),
            maxUses: Number(maxUses),
            expiresAt: new Date(expiresAt)
        }
    })
    sendSuccess(res, "Thêm voucher thành công", voucher);
});

const applyVoucher = asyncHandler(async (req, res) => {
    const { code, orderAmount } = req.body;

    if (!code) {
        throw new AppError("Vui lòng nhập mã giảm giá", 400);
    }

    const result = await voucherService.applyVoucher(code, Number(orderAmount));

    sendSuccess(res, result.message, result);
});

const listVouchers = asyncHandler(async (req, res) => {
    const vouchers = await voucherService.listVouchers();
    sendSuccess(res, "Lấy danh sách voucher thành công", vouchers);
});

export { addVoucher, applyVoucher, listVouchers };

