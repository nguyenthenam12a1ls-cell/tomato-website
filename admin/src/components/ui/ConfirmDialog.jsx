import React, { useEffect } from "react";
import Button from "./Button";

const ConfirmDialog = ({
  open,
  title = "Xác nhận thao tác",
  message,
  confirmLabel = "Xác nhận",
  cancelLabel = "Hủy",
  confirmVariant = "danger",
  loading = false,
  onConfirm,
  onCancel,
}) => {
  useEffect(() => {
    if (!open) return;
    const onKeyDown = (e) => {
      if (e.key === "Escape" && !loading) onCancel?.();
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [open, loading, onCancel]);

  if (!open) return null;

  return (
    <div className="tm-dialog-backdrop" role="dialog" aria-modal="true" onClick={() => !loading && onCancel?.()}>
      <div className="tm-dialog" onClick={(e) => e.stopPropagation()}>
        <div style={{ display: "flex", gap: 12, alignItems: "flex-start" }}>
          <div
            style={{
              width: 40,
              height: 40,
              borderRadius: "9999px",
              background: "var(--tm-error-bg)",
              color: "var(--tm-error-text)",
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
              flexShrink: 0,
            }}
          >
            <span className="material-symbols-outlined" style={{ fontSize: 22 }}>warning</span>
          </div>
          <div>
            <h3 style={{ fontSize: 18, fontWeight: 700, color: "var(--tm-text)" }}>{title}</h3>
            <p style={{ fontSize: 14, color: "var(--tm-text-muted)", marginTop: 6, lineHeight: 1.5 }}>{message}</p>
          </div>
        </div>

        <div style={{ display: "flex", justifyContent: "flex-end", gap: 10, marginTop: 20 }}>
          <Button variant="outline" onClick={onCancel} disabled={loading}>
            {cancelLabel}
          </Button>
          <Button variant={confirmVariant} onClick={onConfirm} loading={loading}>
            {confirmLabel}
          </Button>
        </div>
      </div>
    </div>
  );
};

export default ConfirmDialog;
