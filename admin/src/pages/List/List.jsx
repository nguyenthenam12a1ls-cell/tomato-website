import React, { useCallback, useContext, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { useNavigate } from "react-router-dom";
import { StoreContext } from "../../context/StoreContext";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const List = () => {
    const { url } = useContext(StoreContext);
    const navigate = useNavigate();
    const [list, setList] = useState([]);
    const [loading, setLoading] = useState(true);
    const [search, setSearch] = useState("");
    const [categoryFilter, setCategoryFilter] = useState("");
    const [deleteTarget, setDeleteTarget] = useState(null);
    const [deleting, setDeleting] = useState(false);

    const fetchList = useCallback(async () => {
        setLoading(true);
        try {
            const response = await adminApi.listFoods();
            if (response.data.success) {
                setList(response.data.data || []);
            } else {
                toast.error("Không thể tải danh sách món");
            }
        } catch {
            toast.error("Lỗi tải danh sách món");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchList();
    }, [fetchList]);

    const confirmRemoveFood = async () => {
        if (!deleteTarget) return;
        setDeleting(true);
        try {
            const response = await adminApi.removeFood(deleteTarget.id);
            if (response.data.success) {
                toast.success(response.data.message || "Đã xóa món ăn");
                setDeleteTarget(null);
                await fetchList();
            } else {
                toast.error("Không thể xóa món ăn");
            }
        } catch {
            toast.error("Lỗi khi xóa món ăn");
        } finally {
            setDeleting(false);
        }
    };

    const categories = Array.from(new Set(list.map((f) => f.category).filter(Boolean)));
    const filtered = list.filter((item) => {
        if (categoryFilter && item.category !== categoryFilter) return false;
        const q = search.trim().toLowerCase();
        if (!q) return true;
        return (
            item.name?.toLowerCase().includes(q) ||
            item.restaurant?.name?.toLowerCase().includes(q)
        );
    });

    const columns = [
        {
            key: "image",
            label: "Món ăn",
            render: (item) => (
                <div style={{ display: "flex", alignItems: "center", gap: 12 }}>
                    <img
                        src={`${url}/images/${item.image}`}
                        alt={item.name}
                        style={{ width: 48, height: 48, borderRadius: 10, objectFit: "cover" }}
                    />
                    <div>
                        <div style={{ fontWeight: 700 }}>{item.name}</div>
                        <div style={{ fontSize: 12, color: "var(--tm-text-muted)" }}>
                            {item.restaurant?.name || "Hệ thống Tomato"}
                        </div>
                    </div>
                </div>
            ),
        },
        {
            key: "category",
            label: "Danh mục",
            render: (item) => <Badge variant="neutral">{item.category}</Badge>,
        },
        {
            key: "price",
            label: "Giá bán",
            render: (item) => (
                <div>
                    <strong style={{ color: "var(--tm-primary)" }}>
                        ${Number(item.effectivePrice ?? item.price).toFixed(2)}
                    </strong>
                    {item.activeFlashSale && (
                        <Badge variant="primary" style={{ marginLeft: 6 }}>
                            -{item.discountPercent}%
                        </Badge>
                    )}
                </div>
            ),
        },
        {
            key: "stock",
            label: "Kho & Trạng thái",
            render: (item) => (
                <div style={{ display: "flex", alignItems: "center", gap: 6 }}>
                    <Badge variant={item.isAvailable !== false && (item.stockQuantity ?? 0) > 0 ? "success" : "error"}>
                        {item.isAvailable === false
                            ? "Tạm ngưng"
                            : `Còn ${item.stockQuantity ?? 0}`}
                    </Badge>
                </div>
            ),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (item) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                    <Button size="sm" variant="secondary" onClick={() => navigate(`/edit/${item.id}`)}>
                        Sửa
                    </Button>
                    <Button size="sm" variant="danger" onClick={() => setDeleteTarget(item)}>
                        Xóa
                    </Button>
                </div>
            ),
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Danh sách Món ăn</h1>
                    <p className="tm-page-subtitle">Quản lý thực đơn, giá bán và tồn kho toàn sàn ({filtered.length} món)</p>
                </div>
                <Button onClick={() => navigate("/add")}>+ Thêm món mới</Button>
            </div>

            <div className="tm-card tm-toolbar">
                <input
                    className="tm-input"
                    style={{ maxWidth: 320 }}
                    placeholder="Tìm tên món hoặc tên nhà hàng..."
                    value={search}
                    onChange={(e) => setSearch(e.target.value)}
                />
                <select
                    className="tm-select"
                    style={{ maxWidth: 190 }}
                    value={categoryFilter}
                    onChange={(e) => setCategoryFilter(e.target.value)}
                >
                    <option value="">Tất cả danh mục</option>
                    {categories.map((cat) => (
                        <option key={cat} value={cat}>
                            {cat}
                        </option>
                    ))}
                </select>
            </div>

            <DataTable
                columns={columns}
                data={filtered}
                loading={loading}
                emptyTitle="Không có món ăn nào"
            />

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa món ăn"
                description={`Bạn chắc chắn muốn xóa món "${deleteTarget?.name}"?`}
                confirmText="Xóa món"
                variant="danger"
                loading={deleting}
                onConfirm={confirmRemoveFood}
                onCancel={() => !deleting && setDeleteTarget(null)}
            />
        </div>
    );
};

export default List;
