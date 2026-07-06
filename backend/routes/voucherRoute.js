import express from "express";
import { addVoucher, applyVoucher, listVouchers } from "../controllers/voucherController.js";
import authMiddleware from "../middleware/auth.js";
import { generalLimiter } from "../middleware/rateLimiter.js";
import adminAuth from "../middleware/adminAuth.js";
const voucherRouter = express.Router();

voucherRouter.post('/apply', generalLimiter, authMiddleware, applyVoucher);
voucherRouter.get('/list', generalLimiter, listVouchers);
voucherRouter.post('/add', generalLimiter, adminAuth, addVoucher);


export default voucherRouter;