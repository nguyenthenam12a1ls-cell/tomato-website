import React, { useContext, useEffect } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { toast } from 'react-toastify';
import { CartContext } from "../../Context/CartContext";
import { orderApi } from '../../api/orderApi';

const Verify = () => {
    const [searchParams] = useSearchParams();
    const success = searchParams.get("success");
    const orderId = searchParams.get("orderId");
    const sessionId = searchParams.get("session_id");

    const { setCartItems } = useContext(CartContext);
    const navigate = useNavigate();

    useEffect(() => {
        const verifyPayment = async () => {
            const parsedOrderId = Number(orderId);
            if (!orderId || Number.isNaN(parsedOrderId) || parsedOrderId <= 0) {
                toast.error("Mã đơn hàng không hợp lệ.");
                navigate("/myorders");
                return;
            }
            try {
                const response = await orderApi.verifyOrder({ success, orderId: parsedOrderId, sessionId });
                if (response.data.success) {
                    setCartItems({});
                    toast.success("Thanh toán đơn hàng thành công!");
                    navigate('/myorders');
                } else {
                    toast.error("Thanh toán thất bại hoặc đơn hàng đã bị hủy.");
                    navigate("/cart");
                }
            } catch (error) {
                toast.error(error.response?.data?.message || "Không thể xác minh giao dịch thanh toán.");
                navigate("/myorders");
            }
        };

        verifyPayment();
    }, [success, orderId, sessionId, setCartItems, navigate]);

    return (
        <div className="min-h-screen flex flex-col items-center justify-center bg-background">
            <div className="relative flex justify-center items-center">
                <div className="absolute animate-ping w-20 h-20 rounded-full bg-primary/30"></div>
                <div className="w-16 h-16 rounded-full border-4 border-primary/20 border-t-primary animate-spin shadow-lg z-10"></div>
            </div>
            <h2 className="mt-8 font-headline-md text-[20px] font-bold text-on-surface">Đang xử lý thanh toán...</h2>
            <p className="text-on-surface-variant font-body-md mt-2">Vui lòng không đóng cửa sổ này.</p>
        </div>
    );
};

export default Verify;
