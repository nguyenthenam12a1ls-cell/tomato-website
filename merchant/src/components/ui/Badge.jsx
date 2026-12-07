import React from "react";

const Badge = ({ children, variant = "neutral", className = "" }) => {
  return (
    <span className={`tm-badge tm-badge-${variant} ${className}`}>
      {children}
    </span>
  );
};

export default Badge;
