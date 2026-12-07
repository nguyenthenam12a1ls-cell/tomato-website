import React from "react";
import Button from "./Button";

const EmptyState = ({
    icon = "inbox",
    title = "Không có dữ liệu",
    description = "",
    actionLabel = "",
    onAction = null,
    className = "",
}) => {
    return (
        <div className={`flex flex-col items-center justify-center py-12 px-6 text-center bg-surface-container-lowest rounded-2xl border border-outline-variant/30 ${className}`}>
            <span className="material-symbols-outlined text-5xl text-outline-variant mb-3">{icon}</span>
            <h3 className="font-headline-md text-[18px] font-bold text-on-surface">{title}</h3>
            {description && <p className="text-sm text-on-surface-variant mt-1 max-w-md">{description}</p>}
            {actionLabel && onAction && (
                <Button className="mt-5" onClick={onAction}>
                    {actionLabel}
                </Button>
            )}
        </div>
    );
};

export default EmptyState;
