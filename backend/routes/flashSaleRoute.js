import express from "express";
import { getActiveFlashSales, addFlashSale, deleteFlashSale } from "../controllers/flashSaleController.js";
import authMiddleware from "../middleware/auth.js";
import adminAuth from "../middleware/adminAuth.js";

const flashSaleRouter = express.Router();

// Public: Ai cũng xem được danh sách Flash Sale đang chạy
flashSaleRouter.get("/list", getActiveFlashSales);

// Admin only: Tạo Flash Sale mới (cần auth trước, rồi kiểm tra role admin)
flashSaleRouter.post("/add", authMiddleware, adminAuth, addFlashSale);

// Admin only: Xóa Flash Sale theo id
flashSaleRouter.delete("/:id", authMiddleware, adminAuth, deleteFlashSale);

export default flashSaleRouter;
