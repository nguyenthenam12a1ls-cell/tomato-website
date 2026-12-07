import React from "react";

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
      className={`tm-btn tm-btn-${variant} tm-btn-${size} ${className}`}
      {...props}
    >
      {loading && (
        <span className="material-symbols-outlined" style={{ fontSize: 18 }}>
          progress_activity
        </span>
      )}
      {children}
    </button>
  );
};

export default Button;
