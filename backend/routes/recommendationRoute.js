import express from "express";
import { getRecommendations } from "../controllers/recommendationController.js";
import authMiddleware from "../middleware/auth.js";

const recommendationRouter = express.Router();

// Gợi ý món ăn (cần đăng nhập)
recommendationRouter.get("/", authMiddleware, getRecommendations);

export default recommendationRouter;
