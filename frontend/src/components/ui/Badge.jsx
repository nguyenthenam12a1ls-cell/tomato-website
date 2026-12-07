import React from "react";

const BADGE_VARIANTS = {
    primary: "bg-primary-fixed text-on-primary-fixed-variant border-primary/20",
    success: "bg-emerald-50 text-emerald-700 border-emerald-200",
    warning: "bg-amber-50 text-amber-800 border-amber-200",
    error: "bg-error-container text-on-error-container border-error/20",
    info: "bg-sky-50 text-sky-700 border-sky-200",
    neutral: "bg-surface-container text-on-surface-variant border-outline-variant/50",
};

const Badge = ({ children, variant = "neutral", className = "" }) => {
    return (
        <span
            className={`inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full text-[11px] font-bold border whitespace-nowrap ${BADGE_VARIANTS[variant] || BADGE_VARIANTS.neutral} ${className}`}
        >
            {children}
        </span>
    );
};

export default Badge;
