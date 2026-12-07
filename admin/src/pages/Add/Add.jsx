import React, { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { assets } from "../../assets/assets";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Button } from "../../components/ui";

const FALLBACK_CATEGORIES = ["Asian", "European", "Americas", "African", "Oceania", "Salad", "Pure Veg", "Desserts"];

const Add = () => {
    const navigate = useNavigate();
    const [image, setImage] = useState(null);
    const [restaurants, setRestaurants] = useState([]);
    const [categories, setCategories] = useState(FALLBACK_CATEGORIES);
    const [saving, setSaving] = useState(false);
    const [data, setData] = useState({
        name: "",
        description: "",
        price: "",
        category: "Asian",
        restaurantId: "",
        stockQuantity: "100",
        isAvailable: "true",
        spicyLevel: "0",
        isVegetarian: "false",
        calories: "0",
        allergensText: "",
    });

    useEffect(() => {
        adminApi
            .listRestaurants()
            .then((res) => {
                if (res.data.success) setRestaurants(res.data.data || []);
            })
            .catch(() => {});
        adminApi
            .listCategories()
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data) && res.data.data.length > 0) {
                    const names = res.data.data.filter((c) => c.isActive !== false).map((c) => c.name);
                    if (names.length > 0) {
                        setCategories(names);
                        setData((prev) => ({ ...prev, category: names[0] }));
                    }
                }
            })
            .catch(() => {});
    }, []);

    const onChangeHandler = (event) => {
        const { name, value } = event.target;
        setData((prev) => ({ ...prev, [name]: value }));
    };

    const onSubmitHandler = async (event) => {
        event.preventDefault();
        if (!image) {
            toast.error("Vui lòng chọn ảnh món ăn");
            return;
        }
        setSaving(true);
        try {
            const formData = new FormData();
            formData.append("name", data.name);
            formData.append("description", data.description);
            formData.append("price", Number(data.price));
            formData.append("category", data.category);
            if (data.restaurantId) formData.append("restaurantId", data.restaurantId);
            formData.append("stockQuantity", data.stockQuantity || "100");
            formData.append("isAvailable", data.isAvailable);
            formData.append("spicyLevel", data.spicyLevel);
            formData.append("isVegetarian", data.isVegetarian);
            formData.append("calories", data.calories || "0");
            formData.append(
                "allergens",
                JSON.stringify(
                    data.allergensText
                        .split(",")
                        .map((s) => s.trim())
                        .filter(Boolean)
                )
            );
            formData.append("image", image);

            const response = await adminApi.addFood(formData);
            if (response.data.success) {
                setData((prev) => ({
                    ...prev,
                    name: "",
                    description: "",
                    price: "",
                    restaurantId: "",
                    stockQuantity: "100",
                    isAvailable: "true",
                    spicyLevel: "0",
                    isVegetarian: "false",
                    calories: "0",
                    allergensText: "",
                }));
                setImage(null);
                toast.success(response.data.message || "Thêm món thành công");
                navigate("/list");
            } else {
                toast.error(response.data.message);
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Thêm món thất bại");
        } finally {
            setSaving(false);
        }
    };

    return (
        <div className="tm-page" style={{ maxWidth: 860 }}>
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Thêm Món ăn Mới</h1>
                    <p className="tm-page-subtitle">Tạo món mới với danh mục động, tồn kho và thông tin dị ứng</p>
                </div>
                <Button type="button" variant="secondary" onClick={() => navigate("/list")}>
                    ← Quay lại danh sách
                </Button>
            </div>

            <form
                className="tm-card"
                style={{ padding: 24, display: "flex", flexDirection: "column", gap: 18 }}
                onSubmit={onSubmitHandler}
            >
                <div className="tm-field">
                    <label>Hình ảnh món ăn *</label>
                    <label
                        htmlFor="image"
                        style={{
                            width: 160,
                            height: 110,
                            border: "2px dashed var(--tm-border)",
                            borderRadius: 12,
                            display: "flex",
                            alignItems: "center",
                            justifyContent: "center",
                            overflow: "hidden",
                            cursor: "pointer",
                            background: "var(--tm-surface-low)",
                        }}
                    >
                        <img
                            src={image ? URL.createObjectURL(image) : assets.upload_area}
                            alt="Upload preview"
                            style={{ width: "100%", height: "100%", objectFit: image ? "cover" : "contain" }}
                        />
                    </label>
                    <input
                        onChange={(e) => setImage(e.target.files?.[0] || null)}
                        type="file"
                        id="image"
                        accept="image/*"
                        hidden
                    />
                </div>

                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Tên món ăn *</label>
                        <input
                            className="tm-input"
                            onChange={onChangeHandler}
                            value={data.name}
                            type="text"
                            name="name"
                            placeholder="VD: Greek Salad"
                            required
                        />
                    </div>
                    <div className="tm-field">
                        <label>Thuộc nhà hàng</label>
                        <select
                            className="tm-select"
                            name="restaurantId"
                            value={data.restaurantId}
                            onChange={onChangeHandler}
                        >
                            <option value="">-- Hệ thống Tomato --</option>
                            {restaurants.map((r) => (
                                <option key={r.id} value={r.id}>
                                    {r.name}
                                </option>
                            ))}
                        </select>
                    </div>
                </div>

                <div className="tm-field">
                    <label>Mô tả chi tiết *</label>
                    <textarea
                        className="tm-textarea"
                        onChange={onChangeHandler}
                        value={data.description}
                        name="description"
                        rows="4"
                        placeholder="Thành phần, hương vị..."
                        required
                    />
                </div>

                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Danh mục *</label>
                        <select
                            className="tm-select"
                            onChange={onChangeHandler}
                            name="category"
                            value={data.category}
                        >
                            {categories.map((c) => (
                                <option key={c} value={c}>
                                    {c}
                                </option>
                            ))}
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Giá bán ($) *</label>
                        <input
                            className="tm-input"
                            onChange={onChangeHandler}
                            value={data.price}
                            type="number"
                            step="0.01"
                            min="0.1"
                            name="price"
                            placeholder="12.00"
                            required
                        />
                    </div>
                    <div className="tm-field">
                        <label>Tồn kho</label>
                        <input
                            className="tm-input"
                            onChange={onChangeHandler}
                            value={data.stockQuantity}
                            type="number"
                            min="0"
                            name="stockQuantity"
                        />
                    </div>
                    <div className="tm-field">
                        <label>Trạng thái bán</label>
                        <select
                            className="tm-select"
                            name="isAvailable"
                            value={data.isAvailable}
                            onChange={onChangeHandler}
                        >
                            <option value="true">Đang bán</option>
                            <option value="false">Tạm ngưng</option>
                        </select>
                    </div>
                </div>

                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Độ cay (0-3)</label>
                        <select
                            className="tm-select"
                            name="spicyLevel"
                            value={data.spicyLevel}
                            onChange={onChangeHandler}
                        >
                            <option value="0">0 — Không cay</option>
                            <option value="1">1 — Cay ít</option>
                            <option value="2">2 — Cay vừa</option>
                            <option value="3">3 — Siêu cay</option>
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Phân loại chay / mặn</label>
                        <select
                            className="tm-select"
                            name="isVegetarian"
                            value={data.isVegetarian}
                            onChange={onChangeHandler}
                        >
                            <option value="false">Món mặn</option>
                            <option value="true">Món chay (Vegetarian)</option>
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Calo ước tính (kcal)</label>
                        <input
                            className="tm-input"
                            type="number"
                            min="0"
                            name="calories"
                            value={data.calories}
                            onChange={onChangeHandler}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Chất gây dị ứng (cách nhau dấu phẩy)</label>
                        <input
                            className="tm-input"
                            name="allergensText"
                            placeholder="VD: tôm, đậu phộng"
                            value={data.allergensText}
                            onChange={onChangeHandler}
                        />
                    </div>
                </div>

                <div>
                    <Button type="submit" disabled={saving}>
                        {saving ? "Đang lưu..." : "Thêm món ăn"}
                    </Button>
                </div>
            </form>
        </div>
    );
};

export default Add;
