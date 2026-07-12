import { prisma } from '../config/prisma.js';
import { sendSuccess } from '../utils/response.js';
import AppError from '../utils/AppError.js';
import asyncHandler from '../utils/asyncHandler.js';

// 1. Lấy danh sách Flash Sale đang active (Public)
const getActiveFlashSales = asyncHandler(async (req, res) => {
    const flashSales = await prisma.flashSale.findMany({
        where: {
            isActive: true,
            endsAt: { gt: new Date() }
        },
        include: { food: true },
        orderBy: { createdAt: 'desc' }
    });
    sendSuccess(res, "Lấy danh sách Flash Sale thành công", flashSales);
});

// 2. Tạo Flash Sale mới (Admin only)
const addFlashSale = asyncHandler(async (req, res) => {
    const { foodId, discountPercent, salePrice, endsAt } = req.body;

    if (!foodId || !discountPercent || !salePrice || !endsAt) {
        throw new AppError("Vui lòng điền đầy đủ thông tin Flash Sale", 400);
    }
    if (new Date(endsAt) <= new Date()) {
        throw new AppError("Ngày kết thúc Flash Sale phải ở tương lai", 400);
    }

    const food = await prisma.food.findUnique({ where: { id: Number(foodId) } });
    if (!food) throw new AppError("Không tìm thấy món ăn", 404);

    const newFlashSale = await prisma.flashSale.create({
        data: {
            foodId: Number(foodId),
            discountPercent: Number(discountPercent),
            salePrice: Number(salePrice),
            endsAt: new Date(endsAt),
        },
        include: { food: true }
    });

    sendSuccess(res, "Tạo Flash Sale thành công!", newFlashSale);
});

// 3. Xóa Flash Sale (Admin only)
const deleteFlashSale = asyncHandler(async (req, res) => {
    const { id } = req.params;

    if (isNaN(Number(id))) throw new AppError("ID không hợp lệ", 400);
    const flashSale = await prisma.flashSale.findUnique({ where: { id: Number(id) } });
    if (!flashSale) throw new AppError("Không tìm thấy Flash Sale", 404);

    await prisma.flashSale.delete({ where: { id: Number(id) } });
    sendSuccess(res, "Xóa Flash Sale thành công!", null);
});

export { getActiveFlashSales, addFlashSale, deleteFlashSale };
