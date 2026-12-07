import React, { useContext, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { useNavigate, useParams } from "react-router-dom";
import { assets } from "../../assets/assets";
import { StoreContext } from "../../context/StoreContext";
import { adminApi } from "../../api/adminApi";
import { Button } from "../../components/ui";

const FALLBACK_CATEGORIES = ["Asian", "European", "Americas", "African", "Oceania", "Salad", "Pure Veg", "Desserts"];

const Edit = () => {
    const { url } = useContext(StoreContext);
    const { foodId } = useParams();
    const navigate = useNavigate();

    const [image, setImage] = useState(null);
    const [imageUrl, setImageUrl] = useState("");
    const [restaurants, setRestaurants] = useState([]);
    const [categories, setCategories] = useState(FALLBACK_CATEGORIES);
    const [saving, setSaving] = useState(false);
    const [data, setData] = useState({
        name: "",
        description: "",
        price: "",
        category: "Salad",
        restaurantId: "",
        stockQuantity: "100",
        isAvailable: "true",
        spicyLevel: "0",
        isVegetarian: "false",
        calories: "0",
        allergensText: "",
    });

    useEffect(() => {
        const loadData = async () => {
            try {
                const [foodRes, restRes, catRes] = await Promise.all([
                    adminApi.getFoodById(foodId),
                    adminApi.listRestaurants(),
                    adminApi.listCategories().catch(() => null),
                ]);
                if (restRes.data.success) setRestaurants(restRes.data.data || []);
                if (catRes?.data?.success && Array.isArray(catRes.data.data) && catRes.data.data.length > 0) {
                    setCategories(catRes.data.data.map((c) => c.name));
                }
                if (foodRes.data.success) {
                    const food = foodRes.data.data;
                    setData({
                        name: food.name || "",
                        description: food.description || "",
                        price: food.price ?? "",
                        category: food.category || "Salad",
                        restaurantId: food.restaurantId ? String(food.restaurantId) : "",
                        stockQuantity: String(food.stockQuantity ?? 100),
                        isAvailable: String(food.isAvailable !== false),
                        spicyLevel: String(food.spicyLevel ?? 0),
                        isVegetarian: String(Boolean(food.isVegetarian)),
                        calories: String(food.calories ?? 0),
                        allergensText: Array.isArray(food.allergens) ? food.allergens.join(", ") : "",
                    });
                    setImageUrl(`${url}/images/${food.image}`);
                }
            } catch {
                toast.error("Không thể tải dữ liệu món ăn");
            }
        };
        loadData();
    }, [url, foodId]);

    const onChangeHandler = (event) => {
        const { name, value } = event.target;
        setData((prev) => ({ ...prev, [name]: value }));
    };

    const onImageChange = (e) => {
        const file = e.target.files?.[0];
        if (!file) return;
        setImage(file);
        setImageUrl(URL.createObjectURL(file));
    };

    const onSubmitHandler = async (event) => {
        event.preventDefault();
        setSaving(true);
        try {
            const formData = new FormData();
            formData.append("id", foodId);
            formData.append("name", data.name);
            formData.append("description", data.description);
            formData.append("price", Number(data.price));
            formData.append("category", data.category);
            formData.append("restaurantId", data.restaurantId);
            formData.append("stockQuantity", data.stockQuantity);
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
            if (image) formData.append("image", image);

            const response = await adminApi.updateFood(formData);
            if (response.data.success) {
                toast.success("Cập nhật món ăn thành công!");
                navigate("/list");
            } else {
                toast.error(response.data.message);
            }
        } catch {
            toast.error("Lỗi API khi cập nhật");
        } finally {
            setSaving(false);
        }
    };

    return (
        <div className="tm-page" style={{ maxWidth: 860 }}>
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Chỉnh sửa Món ăn #{foodId}</h1>
                    <p className="tm-page-subtitle">Cập nhật thông tin hiển thị, dinh dưỡng, nhà hàng sở hữu và tồn kho</p>
                </div>
                <Button variant="outline" onClick={() => navigate("/list")}>
                    Quay lại
                </Button>
            </div>

            <form
                className="tm-card"
                style={{ padding: 24, display: "flex", flexDirection: "column", gap: 18 }}
                onSubmit={onSubmitHandler}
            >
                <div className="tm-field">
                    <label>Hình ảnh món ăn</label>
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
                        }}
                    >
                        <img
                            src={imageUrl || assets.upload_area}
                            alt="Food"
                            style={{ width: "100%", height: "100%", objectFit: "cover" }}
                        />
                    </label>
                    <input onChange={onImageChange} type="file" id="image" accept="image/*" hidden />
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
                        required
                    />
                </div>

                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Danh mục *</label>
                        <select
                            className="tm-select"
                            onChange={onChangeHandler}
                            value={data.category}
                            name="category"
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
                        <label>Calo (kcal)</label>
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
                        <label>Chất gây dị ứng</label>
                        <input
                            className="tm-input"
                            name="allergensText"
                            value={data.allergensText}
                            onChange={onChangeHandler}
                        />
                    </div>
                </div>

                <div>
                    <Button type="submit" disabled={saving}>
                        {saving ? "Đang cập nhật..." : "Lưu thay đổi"}
                    </Button>
                </div>
            </form>
        </div>
    );
};

export default Edit;
