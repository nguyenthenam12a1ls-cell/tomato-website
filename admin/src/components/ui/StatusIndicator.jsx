import React from "react";
import Badge from "./Badge";

const ORDER_META = {
  "food processing": { variant: "warning", label: "Đang chuẩn bị" },
  "out for delivery": { variant: "info", label: "Đang giao hàng" },
  "delivered": { variant: "success", label: "Đã giao" },
  "cancelled": { variant: "error", label: "Đã hủy" },
};

const USER_META = {
  active: { variant: "success", label: "Hoạt động" },
  blocked: { variant: "error", label: "Đã khóa" },
};

const PAYMENT_META = {
  paid: { variant: "success", label: "Đã thanh toán" },
  pending: { variant: "warning", label: "Chờ thanh toán" },
  failed: { variant: "error", label: "Thất bại" },
  refunded: { variant: "neutral", label: "Đã hoàn tiền" },
};

const StatusIndicator = ({ status, type = "order" }) => {
  const key = String(status || "").toLowerCase();
  const map = type === "user" ? USER_META : type === "payment" ? PAYMENT_META : ORDER_META;
  const meta = map[key] || { variant: "neutral", label: status || "—" };

  return <Badge variant={meta.variant}>{meta.label}</Badge>;
};

export default StatusIndicator;
