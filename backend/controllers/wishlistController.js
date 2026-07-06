import { prisma } from '../config/prisma.js';
import { sendSuccess } from '../utils/response.js';
import AppError from '../utils/AppError.js';
import asyncHandler from '../middleware/asyncHandler.js';

// 1. Thêm/Xóa món ăn khỏi danh sách yêu thích (Toggle)
const toggleWishlist = asyncHandler(async (req, res) => {
    const { foodId } = req.body;
    const userId = req.userId; // Từ authMiddleware

    // TODO:
    // - Dùng prisma.wishlist.findUnique (kết hợp @@unique) để kiểm tra xem đã thả tim chưa.
    const wishlist = await prisma.wishlist.findUnique({
        where: {
            userId_foodId: {
                userId: Number(userId),
                foodId: Number(foodId)
            }
        }
    });
    if (wishlist) {
        await prisma.wishlist.delete({
            where: {
                userId: Number(userId),
                foodId: Number(foodId)
            }
        });
        sendSuccess(res, "Đã xóa khỏi danh sách yêu thích", null);
    } else if (!wishlist) {
        await prisma.wishlist.create({
            data: {
                userId: Number(userId),
                foodId: Number(foodId)
            }
        });
        sendSuccess(res, "Đã thêm vào danh sách yêu thích", null);
    }
});

// 2. Lấy toàn bộ danh sách Yêu thích của một User
const getMyWishlist = asyncHandler(async (req, res) => {
    const userId = req.userId;

    // TODO:
    // - Dùng prisma.wishlist.findMany tìm theo userId.
    const wishlist = await prisma.wishlist.findMany({
        where: { userId: Number(userId) },
        include: { food: true }
    });
    sendSuccess(res, "Lấy danh sách yêu thích thành công", wishlist);
});

export { toggleWishlist, getMyWishlist };
