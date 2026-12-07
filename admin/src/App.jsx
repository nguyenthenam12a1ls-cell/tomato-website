import React, { useContext, useState } from "react";
import { Route, Routes } from "react-router-dom";
import { ToastContainer } from "react-toastify";
import "react-toastify/dist/ReactToastify.css";

import { StoreContext } from "./context/StoreContext";
import Auth from "./components/Auth/Auth";
import Navbar from "./components/Navbar/Navbar";
import Sidebar from "./components/Sidebar/Sidebar";
import { TabbedHub } from "./components/ui";

import Dashboard from "./pages/Dashboard/Dashboard";
import Add from "./pages/Add/Add";
import Edit from "./pages/Edit/Edit";
import List from "./pages/List/List";
import Orders from "./pages/Orders/Orders";
import Vouchers from "./pages/Vouchers/Vouchers";
import FlashSales from "./pages/FlashSales/FlashSales";
import Users from "./pages/Users/Users";
import Restaurants from "./pages/Restaurants/Restaurants";
import Categories from "./pages/Categories/Categories";
import Payments from "./pages/Payments/Payments";
import Reviews from "./pages/Reviews/Reviews";
import AuditLogs from "./pages/AuditLogs/AuditLogs";
import Banners from "./pages/Banners/Banners";
import Settings from "./pages/Settings/Settings";
import CmsHomeSections from "./pages/Cms/CmsHomeSections";
import CmsPages from "./pages/Cms/CmsPages";
import CmsFaqs from "./pages/Cms/CmsFaqs";
import PartnerApprovals from "./pages/Partners/PartnerApprovals";
import Tickets from "./pages/Tickets/Tickets";
import Campaigns from "./pages/Campaigns/Campaigns";
import MediaLibrary from "./pages/Media/MediaLibrary";
import Analytics from "./pages/Analytics/Analytics";

const OVERVIEW_TABS = [
    { key: "dashboard", label: "Tổng quan", icon: "dashboard", path: "/", element: <Dashboard /> },
    { key: "analytics", label: "Báo cáo & Hoa hồng", icon: "monitoring", path: "/analytics", element: <Analytics /> },
];

const ORDER_TABS = [
    { key: "orders", label: "Đơn hàng", icon: "receipt_long", path: "/orders", element: <Orders /> },
    { key: "payments", label: "Thanh toán & Hoàn tiền", icon: "payments", path: "/payments", element: <Payments /> },
];

const CATALOG_TABS = [
    {
        key: "foods",
        label: "Món ăn",
        icon: "restaurant_menu",
        path: "/list",
        matchPrefixes: ["/add", "/edit/"],
        element: <List />,
    },
    { key: "categories", label: "Danh mục", icon: "category", path: "/categories", element: <Categories /> },
    { key: "media", label: "Thư viện Media", icon: "perm_media", path: "/media", element: <MediaLibrary /> },
];

const PARTNER_TABS = [
    { key: "restaurants", label: "Nhà hàng", icon: "storefront", path: "/restaurants", element: <Restaurants /> },
    { key: "approvals", label: "Phê duyệt Đối tác", icon: "verified_user", path: "/partner-approvals", element: <PartnerApprovals /> },
];

const MARKETING_TABS = [
    { key: "vouchers", label: "Vouchers", icon: "confirmation_number", path: "/vouchers", element: <Vouchers /> },
    { key: "flashsales", label: "Flash Sales", icon: "bolt", path: "/flashsales", element: <FlashSales /> },
    { key: "campaigns", label: "Chiến dịch", icon: "rocket_launch", path: "/campaigns", element: <Campaigns /> },
];

const CMS_TABS = [
    { key: "sections", label: "Bố cục Trang chủ", icon: "view_agenda", path: "/cms/home-sections", element: <CmsHomeSections /> },
    { key: "banners", label: "Banner Quảng cáo", icon: "campaign", path: "/banners", element: <Banners /> },
    { key: "pages", label: "Trang nội dung", icon: "article", path: "/cms/pages", element: <CmsPages /> },
    { key: "faqs", label: "Hỏi đáp (FAQ)", icon: "quiz", path: "/cms/faqs", element: <CmsFaqs /> },
];

const MODERATION_TABS = [
    { key: "tickets", label: "Khiếu nại & Vi phạm", icon: "support_agent", path: "/tickets", element: <Tickets /> },
    { key: "reviews", label: "Đánh giá", icon: "reviews", path: "/reviews", element: <Reviews /> },
];

const SYSTEM_TABS = [
    { key: "settings", label: "Cài đặt hệ thống", icon: "settings", path: "/settings", element: <Settings /> },
    { key: "audit-logs", label: "Nhật ký Audit Logs", icon: "history", path: "/audit-logs", element: <AuditLogs /> },
];

const App = () => {
    const { token } = useContext(StoreContext);
    const [sidebarOpen, setSidebarOpen] = useState(false);

    if (!token) {
        return (
            <>
                <ToastContainer />
                <Auth />
            </>
        );
    }

    return (
        <div>
            <ToastContainer />
            <Navbar onToggleSidebar={() => setSidebarOpen((prev) => !prev)} />
            <div className="app-content">
                <Sidebar isOpen={sidebarOpen} onClose={() => setSidebarOpen(false)} />
                <main className="admin-main-viewport">
                    <Routes>
                        <Route path="/" element={<TabbedHub tabs={OVERVIEW_TABS} />} />
                        <Route path="/analytics" element={<TabbedHub tabs={OVERVIEW_TABS} />} />

                        <Route path="/orders" element={<TabbedHub tabs={ORDER_TABS} />} />
                        <Route path="/payments" element={<TabbedHub tabs={ORDER_TABS} />} />

                        <Route path="/list" element={<TabbedHub tabs={CATALOG_TABS} />} />
                        <Route path="/add" element={<TabbedHub tabs={CATALOG_TABS}><Add /></TabbedHub>} />
                        <Route path="/edit/:foodId" element={<TabbedHub tabs={CATALOG_TABS}><Edit /></TabbedHub>} />
                        <Route path="/categories" element={<TabbedHub tabs={CATALOG_TABS} />} />
                        <Route path="/media" element={<TabbedHub tabs={CATALOG_TABS} />} />

                        <Route path="/restaurants" element={<TabbedHub tabs={PARTNER_TABS} />} />
                        <Route path="/partner-approvals" element={<TabbedHub tabs={PARTNER_TABS} />} />

                        <Route path="/users" element={<Users />} />

                        <Route path="/vouchers" element={<TabbedHub tabs={MARKETING_TABS} />} />
                        <Route path="/flashsales" element={<TabbedHub tabs={MARKETING_TABS} />} />
                        <Route path="/campaigns" element={<TabbedHub tabs={MARKETING_TABS} />} />

                        <Route path="/cms/home-sections" element={<TabbedHub tabs={CMS_TABS} />} />
                        <Route path="/banners" element={<TabbedHub tabs={CMS_TABS} />} />
                        <Route path="/cms/pages" element={<TabbedHub tabs={CMS_TABS} />} />
                        <Route path="/cms/faqs" element={<TabbedHub tabs={CMS_TABS} />} />

                        <Route path="/tickets" element={<TabbedHub tabs={MODERATION_TABS} />} />
                        <Route path="/reviews" element={<TabbedHub tabs={MODERATION_TABS} />} />

                        <Route path="/settings" element={<TabbedHub tabs={SYSTEM_TABS} />} />
                        <Route path="/audit-logs" element={<TabbedHub tabs={SYSTEM_TABS} />} />
                    </Routes>
                </main>
            </div>
        </div>
    );
};

export default App;
