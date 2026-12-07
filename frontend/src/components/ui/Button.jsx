import React from "react";

const VARIANT_CLASSES = {
    primary: "bg-primary text-on-primary hover:bg-primary-container shadow-sm",
    secondary: "bg-surface-container-high text-on-surface hover:bg-surface-variant",
    outline: "border border-outline-variant bg-surface-container-lowest text-on-surface hover:bg-surface-container-low",
    ghost: "bg-transparent text-on-surface-variant hover:bg-surface-container-low hover:text-on-surface",
    danger: "border border-error text-error bg-transparent hover:bg-error-container",
};

const SIZE_CLASSES = {
    sm: "px-3 py-1.5 text-label-sm rounded-lg",
    md: "px-5 py-2.5 text-label-md rounded-xl",
    lg: "px-6 py-3.5 text-body-md font-bold rounded-xl",
};

const Button = ({
    children,
    variant = "primary",
    size = "md",
    type = "button",
    disabled = false,
    loading = false,
    className = "",
    ...props
}) => {
    return (
        <button
            type={type}
            disabled={disabled || loading}
            className={`inline-flex items-center justify-center gap-2 font-bold transition-all active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed ${VARIANT_CLASSES[variant] || VARIANT_CLASSES.primary} ${SIZE_CLASSES[size] || SIZE_CLASSES.md} ${className}`}
            {...props}
        >
            {loading && <span className="material-symbols-outlined text-[18px] animate-spin">sync</span>}
            {children}
        </button>
    );
};

export default Button;
