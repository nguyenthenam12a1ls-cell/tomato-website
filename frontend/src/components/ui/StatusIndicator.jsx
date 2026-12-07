import React from "react";
import Badge from "./Badge";

const ORDER_STATUS_META = {
    "food processing": { variant: "warning", label: "Đang xử lý", pulse: true },
    "out for delivery": { variant: "info", label: "Đang giao hàng", pulse: true },
    "delivered": { variant: "success", label: "Đã giao", pulse: false },
    "cancelled": { variant: "error", label: "Đã hủy", pulse: false },
};

const PAYMENT_STATUS_META = {
    paid: { variant: "success", label: "Đã thanh toán" },
    pending: { variant: "warning", label: "Chờ thanh toán" },
    failed: { variant: "error", label: "Thanh toán lỗi" },
    refunded: { variant: "neutral", label: "Đã hoàn tiền" },
};

const StatusIndicator = ({ status, type = "order" }) => {
    const key = String(status || "").toLowerCase();
    const meta =
        type === "payment"
            ? PAYMENT_STATUS_META[key] || { variant: "neutral", label: status || "Chờ xử lý", pulse: false }
            : ORDER_STATUS_META[key] || { variant: "neutral", label: status || "Không rõ", pulse: false };

    return (
        <Badge variant={meta.variant}>
            {meta.pulse && <span className="w-1.5 h-1.5 rounded-full bg-current animate-pulse"></span>}
            {meta.label}
        </Badge>
    );
};

export default StatusIndicator;
