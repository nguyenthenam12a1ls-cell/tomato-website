import React from "react";
import { NavLink } from "react-router-dom";
import "./Sidebar.css";

const NAV_GROUPS = [
    {
        title: "Tổng quan",
        items: [{ to: "/", end: true, icon: "analytics", label: "Dashboard & Doanh thu" }],
    },
    {
        title: "Hoạt động Nhà hàng",
        items: [
            { to: "/orders", icon: "receipt_long", label: "Đơn hàng của quán" },
            { to: "/foods", icon: "restaurant_menu", label: "Thực đơn & Tồn kho" },
        ],
    },
    {
        title: "Quản lý Quán",
        items: [
            { to: "/profile", icon: "storefront", label: "Hồ sơ & Giờ mở cửa" },
            { to: "/reviews", icon: "reviews", label: "Đánh giá từ khách" },
        ],
    },
];

const Sidebar = ({ isOpen = false, onClose = () => {} }) => {
    return (
        <>
            {isOpen && <div className="tm-sidebar-overlay" onClick={onClose} />}
            <aside className={`tm-sidebar ${isOpen ? "open" : ""}`}>
                <div className="tm-sidebar-scroll">
                    {NAV_GROUPS.map((group) => (
                        <div key={group.title} className="tm-sidebar-group">
                            <p className="tm-sidebar-group-title">{group.title}</p>
                            <div className="tm-sidebar-links">
                                {group.items.map((item) => (
                                    <NavLink
                                        key={item.to}
                                        to={item.to}
                                        end={Boolean(item.end)}
                                        onClick={onClose}
                                        className={({ isActive }) =>
                                            `tm-sidebar-link ${isActive ? "active" : ""}`
                                        }
                                    >
                                        <span className="material-symbols-outlined tm-sidebar-icon">
                                            {item.icon}
                                        </span>
                                        <span>{item.label}</span>
                                    </NavLink>
                                ))}
                            </div>
                        </div>
                    ))}
                </div>
            </aside>
        </>
    );
};

export default Sidebar;
