import express from "express";
import { addReview, getReviewsByFood } from "../controllers/reviewController.js";
import authMiddleware from "../middleware/auth.js";

const reviewRouter = express.Router();

// Route thêm đánh giá (Cần đăng nhập)
reviewRouter.post("/add", authMiddleware, addReview);

// Route lấy danh sách đánh giá của 1 món ăn (Ai cũng xem được)
reviewRouter.get("/food/:foodId", getReviewsByFood);

export default reviewRouter;
