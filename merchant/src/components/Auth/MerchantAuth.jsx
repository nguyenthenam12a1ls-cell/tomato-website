import React, { useContext, useState } from "react";
import { toast } from "react-toastify";
import { merchantApi } from "../../api/merchantApi";
import { MerchantContext } from "../../context/MerchantContext";
import { Button } from "../ui";

const MerchantAuth = () => {
    const { setToken } = useContext(MerchantContext);
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [submitting, setSubmitting] = useState(false);

    const handleLogin = async (e) => {
        e.preventDefault();
        setSubmitting(true);
        try {
            const res = await merchantApi.login({ email, password });
            if (res.data.success) {
                const candidateToken = res.data.token || res.data.data;
                // Xác minh ngay quyền merchant + nhà hàng được liên kết
                const verify = await merchantApi.getRestaurantProfile(candidateToken);
                if (verify.data.success) {
                    toast.success("Đăng nhập Cổng Đối tác thành công!");
                    setToken(candidateToken);
                } else {
                    toast.error("Tài khoản không có quyền Đối tác Nhà hàng");
                }
            }
        } catch (err) {
            toast.error(
                err.response?.data?.message ||
                    "Đăng nhập thất bại hoặc tài khoản chưa được cấp quyền Đối tác"
            );
        } finally {
            setSubmitting(false);
        }
    };

    return (
        <div
            style={{
                minHeight: "100vh",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                padding: 20,
                background: "var(--tm-surface)",
            }}
        >
            <form
                onSubmit={handleLogin}
                className="tm-card"
                style={{ width: "100%", maxWidth: 420, padding: 32, display: "flex", flexDirection: "column", gap: 18 }}
            >
                <div style={{ textAlign: "center" }}>
                    <div
                        style={{
                            width: 48,
                            height: 48,
                            borderRadius: 14,
                            background: "var(--tm-primary)",
                            color: "#fff",
                            fontWeight: 800,
                            fontSize: 22,
                            display: "inline-flex",
                            alignItems: "center",
                            justifyContent: "center",
                            marginBottom: 12,
                        }}
                    >
                        T
                    </div>
                    <h1 style={{ fontSize: 22, fontWeight: 800 }}>Tomato Merchant Portal</h1>
                    <p style={{ fontSize: 13.5, color: "var(--tm-text-muted)", marginTop: 4 }}>
                        Đăng nhập bằng tài khoản Đối tác Nhà hàng của bạn
                    </p>
                </div>

                <div className="tm-field">
                    <label>Email đối tác *</label>
                    <input
                        className="tm-input"
                        type="email"
                        required
                        placeholder="merchant@restaurant.vn"
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                    />
                </div>

                <div className="tm-field">
                    <label>Mật khẩu *</label>
                    <input
                        className="tm-input"
                        type="password"
                        required
                        placeholder="••••••••"
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                    />
                </div>

                <Button type="submit" size="lg" disabled={submitting}>
                    {submitting ? "Đang xác thực..." : "Đăng nhập Đối tác"}
                </Button>
            </form>
        </div>
    );
};

export default MerchantAuth;
