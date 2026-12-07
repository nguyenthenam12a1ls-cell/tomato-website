import React, { useContext, useState } from "react";
import { Route, Routes } from "react-router-dom";
import { ToastContainer } from "react-toastify";
import "react-toastify/dist/ReactToastify.css";

import { MerchantContext } from "./context/MerchantContext";
import MerchantAuth from "./components/Auth/MerchantAuth";
import Navbar from "./components/Navbar/Navbar";
import Sidebar from "./components/Sidebar/Sidebar";

import Dashboard from "./pages/Dashboard/Dashboard";
import Orders from "./pages/Orders/Orders";
import Foods from "./pages/Foods/Foods";
import RestaurantProfile from "./pages/RestaurantProfile/RestaurantProfile";
import Reviews from "./pages/Reviews/Reviews";

const App = () => {
    const { token } = useContext(MerchantContext);
    const [sidebarOpen, setSidebarOpen] = useState(false);

    if (!token) {
        return (
            <>
                <ToastContainer />
                <MerchantAuth />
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
                        <Route path="/" element={<Dashboard />} />
                        <Route path="/orders" element={<Orders />} />
                        <Route path="/foods" element={<Foods />} />
                        <Route path="/profile" element={<RestaurantProfile />} />
                        <Route path="/reviews" element={<Reviews />} />
                    </Routes>
                </main>
            </div>
        </div>
    );
};

export default App;
