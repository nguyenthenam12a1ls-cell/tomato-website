import React, { useContext } from "react";
import "./Navbar.css";
import { MerchantContext } from "../../context/MerchantContext";
import { StatusIndicator } from "../ui";

const Navbar = ({ onToggleSidebar = () => {} }) => {
    const { setToken, merchantUser, restaurant } = useContext(MerchantContext);

    const logout = () => {
        setToken("");
    };

    return (
        <header className="tm-admin-navbar">
            <div className="tm-admin-navbar-left">
                <button
                    type="button"
                    onClick={onToggleSidebar}
                    className="tm-navbar-menu-btn"
                    aria-label="Mở menu điều hướng"
                >
                    <span className="material-symbols-outlined">menu</span>
                </button>
                <div className="tm-admin-brand">
                    <span className="tm-admin-brand-dot">T</span>
                    <div>
                        <p className="tm-admin-brand-title">
                            Tomato <span>Merchant</span>
                        </p>
                        <p className="tm-admin-brand-sub">
                            {restaurant?.name || "Cổng quản lý Nhà hàng Đối tác"}
                        </p>
                    </div>
                </div>
            </div>

            <div className="tm-admin-navbar-right">
                {restaurant && (
                    <StatusIndicator
                        status={restaurant.isOpen ? "open" : "closed"}
                        type="restaurant"
                    />
                )}
                <span style={{ fontSize: 13, fontWeight: 700, color: "var(--tm-text)" }}>
                    {merchantUser?.name || "Đối tác"}
                </span>
                <button type="button" onClick={logout} className="tm-popup-logout" style={{ width: "auto" }}>
                    <span className="material-symbols-outlined" style={{ fontSize: 17 }}>
                        logout
                    </span>
                    Đăng xuất
                </button>
            </div>
        </header>
    );
};

export default Navbar;
