// backend/controllers/recommendationController.js
import { prisma } from '../config/prisma.js';
import { sendSuccess } from '../utils/response.js';
import asyncHandler from '../utils/asyncHandler.js';
import AppError from '../utils/AppError.js';
const getRecommendations = asyncHandler(async (req, res) => {
    const userId = req.userId;

    if (!userId) throw new AppError("Không xác định được người dùng", 401);

    const pastOrders = await prisma.orderItem.findMany({
        where: {
            order: {
                userId: Number(userId)
            }
        },
        include: {
            food: true,
        }
    });

    // Bước 2: Đếm category nào xuất hiện nhiều nhất
    const categoryCount = {};
    pastOrders.forEach(item => {
        const category = item.food?.category;
        if (category) {
            categoryCount[category] = (categoryCount[category] || 0) + 1;
        }
    });

    // Bước 3: Tìm category phổ biến nhất
    const topCategory = Object.keys(categoryCount).sort(
        (a, b) => categoryCount[b] - categoryCount[a]
    )[0];

    // Bước 4: Lấy 4 món thuộc category đó
    // Nếu không có lịch sử (topCategory = undefined) → lấy 4 món mới nhất
    const recommendations = await prisma.food.findMany({
        where: topCategory ? { category: topCategory } : {},
        orderBy: { createdAt: 'desc' },
        take: 4
    });

    sendSuccess(res, "Gợi ý món ăn thành công", recommendations);
});

export { getRecommendations };
