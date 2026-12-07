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
        <div
            className="fixed inset-0 z-[120] flex items-center justify-center bg-black/50 backdrop-blur-xs p-4"
            role="dialog"
            aria-modal="true"
            onClick={() => !loading && onCancel?.()}
        >
            <div
                className="bg-surface-container-lowest w-full max-w-md rounded-2xl border border-outline-variant/40 shadow-2xl p-6 space-y-4"
                onClick={(e) => e.stopPropagation()}
            >
                <div className="flex items-start gap-3">
                    <div className="w-10 h-10 rounded-full bg-error-container text-error flex items-center justify-center shrink-0">
                        <span className="material-symbols-outlined text-[22px]">warning</span>
                    </div>
                    <div>
                        <h3 className="font-headline-md text-[18px] font-bold text-on-surface">{title}</h3>
                        <p className="text-body-md text-sm text-on-surface-variant mt-1 leading-relaxed">{message}</p>
                    </div>
                </div>

                <div className="flex justify-end gap-3 pt-2">
                    <Button variant="outline" size="md" onClick={onCancel} disabled={loading}>
                        {cancelLabel}
                    </Button>
                    <Button variant={confirmVariant} size="md" onClick={onConfirm} loading={loading}>
                        {confirmLabel}
                    </Button>
                </div>
            </div>
        </div>
    );
};

export default ConfirmDialog;
