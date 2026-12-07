import React from "react";
import Button from "./Button";

const EmptyState = ({
  icon = "inbox",
  title = "Không có dữ liệu",
  description = "",
  actionLabel = "",
  onAction = null,
}) => {
  return (
    <div
      className="tm-card"
      style={{
        padding: "40px 24px",
        textAlign: "center",
        display: "flex",
        flexDirection: "column",
        alignItems: "center",
        gap: 8,
      }}
    >
      <span className="material-symbols-outlined" style={{ fontSize: 44, color: "var(--tm-border)" }}>
        {icon}
      </span>
      <h4 style={{ fontSize: 16, fontWeight: 700, color: "var(--tm-text)" }}>{title}</h4>
      {description && <p style={{ fontSize: 13, color: "var(--tm-text-muted)", maxWidth: 420 }}>{description}</p>}
      {actionLabel && onAction && (
        <Button style={{ marginTop: 8 }} onClick={onAction}>
          {actionLabel}
        </Button>
      )}
    </div>
  );
};

export default EmptyState;
