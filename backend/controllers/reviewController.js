import { prisma } from '../config/prisma.js';
import { sendSuccess } from '../utils/response.js';
import AppError from '../utils/AppError.js';
import asyncHandler from '../utils/asyncHandler.js';

// 1. Thêm đánh giá mới (Dành cho Khách hàng đã đăng nhập)
const addReview = asyncHandler(async (req, res) => {
    // Thông tin lấy từ Client
    const { foodId, rating, comment } = req.body;
    // userId lấy từ token (authMiddleware)
    const userId = req.userId;

    // TODO:
    // 1. Validate: Kiểm tra rating có nằm từ 1 -> 5 không? Nếu không ném lỗi.
    if (rating < 1 || rating > 5) {
        throw new AppError("Rating phải nằm giữa 1 đến 5 sao", 400);
    }

    if (!comment || comment.trim() === '') {
        throw new AppError("Vui lòng nhập nội dung đánh giá", 400);
    }

    // 2. Tùy chọn nâng cao: Bạn có thể kiểm tra xem userId này đã từng mua món foodId này chưa? (Gợi ý: Tìm trong OrderItem xem có không)
    const order = await prisma.orderItem.findFirst({
        where: {
            foodId: Number(foodId),
            order: {
                userId: Number(userId),
            }
        }
    });
    if (!order) {
        throw new AppError("Bạn chưa mua món này", 400);
    }
    // 3. Sử dụng prisma.review.create để lưu đánh giá vào DB.
    const review = await prisma.review.create({
        data: {
            userId: userId,
            foodId: Number(foodId),
            rating: rating,
            comment: comment
        }
    });
    sendSuccess(res, "Thêm đánh giá thành công", review);
});

// 2. Lấy danh sách đánh giá của một món ăn cụ thể
const getReviewsByFood = asyncHandler(async (req, res) => {
    const { foodId } = req.params;
    // Gợi ý: Dùng include: { user: { select: { name: true, avatar: true } } } để lấy luôn tên người đánh giá.
    const review = await prisma.review.findMany({
        where: { foodId: parseInt(foodId) },
        include: { user: { select: { name: true, avatar: true } } }
    });
    sendSuccess(res, "Lấy danh sách đánh giá thành công", review);
});

export { addReview, getReviewsByFood };
