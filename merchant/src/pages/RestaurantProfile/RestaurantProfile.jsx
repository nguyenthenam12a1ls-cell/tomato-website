import React, { useContext, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { merchantApi } from "../../api/merchantApi";
import { MerchantContext } from "../../context/MerchantContext";
import { Button } from "../../components/ui";

const RestaurantProfile = () => {
    const { restaurant, refreshProfile } = useContext(MerchantContext);
    const [saving, setSaving] = useState(false);
    const [coverFile, setCoverFile] = useState(null);
    const [logoFile, setLogoFile] = useState(null);

    const [form, setForm] = useState({
        name: "",
        description: "",
        address: "",
        province: "",
        district: "",
        hours: "08:00-22:00",
        deliveryTime: "30-45'",
        deliveryFee: "15k ship",
        isOpen: true,
        tags: "",
    });

    useEffect(() => {
        if (restaurant) {
            setForm({
                name: restaurant.name || "",
                description: restaurant.description || "",
                address: restaurant.address || "",
                province: restaurant.province || "",
                district: restaurant.district || "",
                hours: restaurant.hours || "08:00-22:00",
                deliveryTime: restaurant.deliveryTime || "30-45'",
                deliveryFee: restaurant.deliveryFee || "15k ship",
                isOpen: Boolean(restaurant.isOpen),
                tags: Array.isArray(restaurant.tags) ? restaurant.tags.join(", ") : "",
            });
        }
    }, [restaurant]);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const fd = new FormData();
            Object.entries(form).forEach(([key, val]) => {
                if (key === "tags") {
                    fd.append(
                        "tags",
                        JSON.stringify(
                            String(val)
                                .split(",")
                                .map((s) => s.trim())
                                .filter(Boolean)
                        )
                    );
                } else {
                    fd.append(key, String(val));
                }
            });
            if (coverFile) fd.append("image", coverFile);
            if (logoFile) fd.append("logo", logoFile);

            const res = await merchantApi.updateRestaurantProfile(fd);
            if (res.data.success) {
                toast.success("Cập nhật hồ sơ nhà hàng thành công!");
                setCoverFile(null);
                setLogoFile(null);
                await refreshProfile();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu thông tin thất bại");
        } finally {
            setSaving(false);
        }
    };

    return (
        <div className="tm-page" style={{ maxWidth: 860 }}>
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Hồ sơ & Cài đặt Nhà hàng</h1>
                    <p className="tm-page-subtitle">Cập nhật giờ mở cửa, trạng thái nhận đơn và địa chỉ quán</p>
                </div>
            </div>

            <form
                className="tm-card"
                style={{ padding: 24, display: "flex", flexDirection: "column", gap: 18 }}
                onSubmit={handleSubmit}
            >
                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Tên nhà hàng *</label>
                        <input
                            className="tm-input"
                            required
                            value={form.name}
                            onChange={(e) => setForm({ ...form, name: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Trạng thái nhận đơn</label>
                        <select
                            className="tm-select"
                            value={String(form.isOpen)}
                            onChange={(e) => setForm({ ...form, isOpen: e.target.value === "true" })}
                        >
                            <option value="true">Đang mở cửa nhận đơn</option>
                            <option value="false">Tạm đóng cửa</option>
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Giờ hoạt động</label>
                        <input
                            className="tm-input"
                            value={form.hours}
                            onChange={(e) => setForm({ ...form, hours: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Thời gian chuẩn bị dự kiến</label>
                        <input
                            className="tm-input"
                            value={form.deliveryTime}
                            onChange={(e) => setForm({ ...form, deliveryTime: e.target.value })}
                        />
                    </div>
                </div>

                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Địa chỉ quán *</label>
                        <input
                            className="tm-input"
                            required
                            value={form.address}
                            onChange={(e) => setForm({ ...form, address: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Quận / Huyện</label>
                        <input
                            className="tm-input"
                            value={form.district}
                            onChange={(e) => setForm({ ...form, district: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Tỉnh / Thành phố</label>
                        <input
                            className="tm-input"
                            value={form.province}
                            onChange={(e) => setForm({ ...form, province: e.target.value })}
                        />
                    </div>
                </div>

                <div className="tm-field">
                    <label>Giới thiệu nhà hàng *</label>
                    <textarea
                        className="tm-textarea"
                        rows={3}
                        required
                        value={form.description}
                        onChange={(e) => setForm({ ...form, description: e.target.value })}
                    />
                </div>

                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Tags ẩm thực (cách nhau bởi dấu phẩy)</label>
                        <input
                            className="tm-input"
                            value={form.tags}
                            onChange={(e) => setForm({ ...form, tags: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Đổi ảnh bìa quán</label>
                        <input
                            type="file"
                            accept="image/*"
                            onChange={(e) => setCoverFile(e.target.files?.[0] || null)}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Đổi Logo quán</label>
                        <input
                            type="file"
                            accept="image/*"
                            onChange={(e) => setLogoFile(e.target.files?.[0] || null)}
                        />
                    </div>
                </div>

                <div>
                    <Button type="submit" disabled={saving}>
                        {saving ? "Đang lưu..." : "Lưu thay đổi"}
                    </Button>
                </div>
            </form>
        </div>
    );
};

export default RestaurantProfile;
