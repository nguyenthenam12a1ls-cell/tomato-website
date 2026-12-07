import React from "react";
import { NavLink, useLocation } from "react-router-dom";
import "./Sidebar.css";

const NAV_GROUPS = [
    {
        title: "Tổng quan",
        items: [
            {
                to: "/",
                end: true,
                icon: "dashboard",
                label: "Dashboard & Báo cáo",
                matchPaths: ["/", "/analytics"],
            },
        ],
    },
    {
        title: "Kinh doanh & Vận hành",
        items: [
            {
                to: "/orders",
                icon: "receipt_long",
                label: "Đơn hàng & Thanh toán",
                matchPaths: ["/orders", "/payments"],
            },
            {
                to: "/list",
                icon: "restaurant_menu",
                label: "Thực đơn & Danh mục",
                matchPaths: ["/list", "/add", "/categories", "/media"],
                matchPrefixes: ["/edit/"],
            },
            {
                to: "/restaurants",
                icon: "storefront",
                label: "Nhà hàng & Đối tác",
                matchPaths: ["/restaurants", "/partner-approvals"],
            },
            {
                to: "/users",
                icon: "group",
                label: "Tài khoản & Quyền",
            },
        ],
    },
    {
        title: "Marketing & Website",
        items: [
            {
                to: "/vouchers",
                icon: "campaign",
                label: "Marketing & Ưu đãi",
                matchPaths: ["/vouchers", "/flashsales", "/campaigns"],
            },
            {
                to: "/cms/home-sections",
                icon: "web",
                label: "Website CMS",
                matchPaths: ["/cms/home-sections", "/banners", "/cms/pages", "/cms/faqs"],
            },
        ],
    },
    {
        title: "Kiểm duyệt & Hệ thống",
        items: [
            {
                to: "/tickets",
                icon: "support_agent",
                label: "Kiểm duyệt & Hỗ trợ",
                matchPaths: ["/tickets", "/reviews"],
            },
            {
                to: "/settings",
                icon: "settings",
                label: "Cài đặt & Nhật ký",
                matchPaths: ["/settings", "/audit-logs"],
            },
        ],
    },
];

const Sidebar = ({ isOpen = false, onClose = () => {} }) => {
    const { pathname } = useLocation();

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
                                        className={({ isActive }) => {
                                            const matched =
                                                isActive ||
                                                item.matchPaths?.includes(pathname) ||
                                                item.matchPrefixes?.some((prefix) =>
                                                    pathname.startsWith(prefix)
                                                );
                                            return `tm-sidebar-link ${matched ? "active" : ""}`;
                                        }}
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
