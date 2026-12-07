import React, { useState, useContext } from "react";
import "./Navbar.css";
import { assets } from "../../assets/assets";
import { StoreContext } from "../../context/StoreContext";
import { useNavigate } from "react-router-dom";

const Navbar = ({ onToggleSidebar = () => {} }) => {
    const { setToken, adminData } = useContext(StoreContext);
    const [showProfilePopup, setShowProfilePopup] = useState(false);
    const navigate = useNavigate();

    const logout = () => {
        setToken("");
        setShowProfilePopup(false);
        navigate("/");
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
                <div className="tm-admin-brand" onClick={() => navigate("/")}>
                    <span className="tm-admin-brand-dot">T</span>
                    <div>
                        <p className="tm-admin-brand-title">
                            Tomato <span>Super Admin</span>
                        </p>
                        <p className="tm-admin-brand-sub">Multi-Restaurant Operations Console</p>
                    </div>
                </div>
            </div>

            <div className="tm-admin-navbar-right">
                <span className="tm-badge tm-badge-primary">Admin Role</span>
                <button
                    type="button"
                    className="tm-profile-trigger"
                    onClick={() => setShowProfilePopup((prev) => !prev)}
                >
                    <img src={assets.profile_image} alt="Admin Avatar" />
                    <span className="tm-profile-name">{adminData?.name || "Admin"}</span>
                    <span className="material-symbols-outlined" style={{ fontSize: 18 }}>
                        expand_more
                    </span>
                </button>

                {showProfilePopup && (
                    <div className="tm-profile-popup tm-card">
                        <div className="tm-popup-user">
                            <img src={assets.profile_image} alt="Avatar" />
                            <div>
                                <h4>{adminData?.name || "Super Admin"}</h4>
                                <p>{adminData?.email || "..."}</p>
                            </div>
                        </div>
                        <button type="button" onClick={logout} className="tm-popup-logout">
                            <span className="material-symbols-outlined" style={{ fontSize: 18 }}>
                                logout
                            </span>
                            Đăng xuất
                        </button>
                    </div>
                )}
            </div>
        </header>
    );
};

export default Navbar;
