import express from "express";
import { toggleWishlist, getMyWishlist } from "../controllers/wishlistController.js";
import authMiddleware from "../middleware/auth.js";

const wishlistRouter = express.Router();

// Toggle thả tim / bỏ tim (cần đăng nhập)
wishlistRouter.post("/toggle", authMiddleware, toggleWishlist);

// Lấy danh sách yêu thích của mình (cần đăng nhập)
wishlistRouter.get("/my", authMiddleware, getMyWishlist);

export default wishlistRouter;
