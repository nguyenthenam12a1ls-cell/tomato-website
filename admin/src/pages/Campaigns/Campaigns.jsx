import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, ConfirmDialog, DataTable } from "../../components/ui";

const EMPTY_CAMPAIGN = {
    id: null,
    name: "",
    slug: "",
    description: "",
    status: "draft",
    startsAt: "",
    endsAt: "",
};

const toDateTimeLocal = (val) => {
    if (!val) return "";
    const d = new Date(val);
    if (Number.isNaN(d.getTime())) return "";
    const offset = d.getTimezoneOffset() * 60000;
    return new Date(d.getTime() - offset).toISOString().slice(0, 16);
};

const Campaigns = () => {
    const [campaigns, setCampaigns] = useState([]);
    const [loading, setLoading] = useState(true);
    const [form, setForm] = useState(EMPTY_CAMPAIGN);
    const [saving, setSaving] = useState(false);
    const [deleteTarget, setDeleteTarget] = useState(null);

    const fetchCampaigns = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listCampaigns();
            if (res.data.success) setCampaigns(res.data.data || []);
        } catch {
            toast.error("Không thể tải danh sách chiến dịch");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchCampaigns();
    }, [fetchCampaigns]);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const payload = {
                name: form.name,
                slug: form.slug || undefined,
                description: form.description,
                status: form.status,
                startsAt: form.startsAt ? new Date(form.startsAt).toISOString() : null,
                endsAt: form.endsAt ? new Date(form.endsAt).toISOString() : null,
            };
            const res = form.id
                ? await adminApi.updateCampaign(form.id, payload)
                : await adminApi.createCampaign(payload);
            if (res.data.success) {
                toast.success(form.id ? "Cập nhật chiến dịch thành công" : "Tạo chiến dịch thành công");
                setForm(EMPTY_CAMPAIGN);
                fetchCampaigns();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu chiến dịch thất bại");
        } finally {
            setSaving(false);
        }
    };

    const confirmDelete = async () => {
        if (!deleteTarget) return;
        setSaving(true);
        try {
            const res = await adminApi.deleteCampaign(deleteTarget.id);
            if (res.data.success) {
                toast.success("Đã xóa chiến dịch");
                setDeleteTarget(null);
                fetchCampaigns();
            }
        } catch {
            toast.error("Xóa thất bại");
        } finally {
            setSaving(false);
        }
    };

    const columns = [
        {
            key: "name",
            label: "Chiến dịch",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.name}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-primary)" }}>/{row.slug}</div>
                </div>
            ),
        },
        { key: "description", label: "Mô tả" },
        {
            key: "status",
            label: "Trạng thái",
            render: (row) => (
                <Badge
                    variant={
                        row.status === "active"
                            ? "success"
                            : row.status === "ended"
                            ? "neutral"
                            : "warning"
                    }
                >
                    {row.status}
                </Badge>
            ),
        },
        {
            key: "window",
            label: "Khung thời gian",
            render: (row) => (
                <div style={{ fontSize: 12 }}>
                    <div>Bắt đầu: {row.startsAt ? new Date(row.startsAt).toLocaleDateString("vi-VN") : "Ngay lập tức"}</div>
                    <div>Kết thúc: {row.endsAt ? new Date(row.endsAt).toLocaleDateString("vi-VN") : "Không giới hạn"}</div>
                </div>
            ),
        },
        {
            key: "actions",
            label: "Thao tác",
            align: "right",
            render: (row) => (
                <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                    <Button
                        size="sm"
                        variant="secondary"
                        onClick={() =>
                            setForm({
                                id: row.id,
                                name: row.name,
                                slug: row.slug,
                                description: row.description || "",
                                status: row.status || "draft",
                                startsAt: toDateTimeLocal(row.startsAt),
                                endsAt: toDateTimeLocal(row.endsAt),
                            })
                        }
                    >
                        Sửa
                    </Button>
                    <Button size="sm" variant="danger" onClick={() => setDeleteTarget(row)}>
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
                    <h1 className="tm-page-title">Quản lý Chiến dịch Marketing</h1>
                    <p className="tm-page-subtitle">Lên kế hoạch các đợt khuyến mãi theo mùa và sự kiện toàn sàn</p>
                </div>
            </div>

            <form className="tm-card" style={{ padding: 20 }} onSubmit={handleSubmit}>
                <h3 style={{ fontWeight: 700, fontSize: 15, marginBottom: 14 }}>
                    {form.id ? `Chỉnh sửa chiến dịch #${form.id}` : "Tạo chiến dịch mới"}
                </h3>
                <div className="tm-form-grid">
                    <div className="tm-field">
                        <label>Tên chiến dịch *</label>
                        <input
                            className="tm-input"
                            required
                            value={form.name}
                            onChange={(e) => setForm({ ...form, name: e.target.value })}
                            placeholder="VD: Lễ Hội Ẩm Thực Hè"
                        />
                    </div>
                    <div className="tm-field">
                        <label>Slug (tự tạo nếu để trống)</label>
                        <input
                            className="tm-input"
                            value={form.slug}
                            onChange={(e) => setForm({ ...form, slug: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Trạng thái</label>
                        <select
                            className="tm-select"
                            value={form.status}
                            onChange={(e) => setForm({ ...form, status: e.target.value })}
                        >
                            <option value="draft">Draft</option>
                            <option value="active">Active</option>
                            <option value="ended">Ended</option>
                        </select>
                    </div>
                    <div className="tm-field">
                        <label>Bắt đầu lúc</label>
                        <input
                            type="datetime-local"
                            className="tm-input"
                            value={form.startsAt}
                            onChange={(e) => setForm({ ...form, startsAt: e.target.value })}
                        />
                    </div>
                    <div className="tm-field">
                        <label>Kết thúc lúc</label>
                        <input
                            type="datetime-local"
                            className="tm-input"
                            value={form.endsAt}
                            onChange={(e) => setForm({ ...form, endsAt: e.target.value })}
                        />
                    </div>
                </div>
                <div className="tm-field" style={{ marginTop: 12 }}>
                    <label>Mô tả chiến dịch</label>
                    <textarea
                        className="tm-textarea"
                        rows={2}
                        value={form.description}
                        onChange={(e) => setForm({ ...form, description: e.target.value })}
                    />
                </div>
                <div style={{ display: "flex", gap: 10, marginTop: 14 }}>
                    <Button type="submit" disabled={saving}>
                        {form.id ? "Cập nhật chiến dịch" : "Tạo chiến dịch"}
                    </Button>
                    {form.id && (
                        <Button type="button" variant="outline" onClick={() => setForm(EMPTY_CAMPAIGN)}>
                            Hủy sửa
                        </Button>
                    )}
                </div>
            </form>

            <DataTable
                columns={columns}
                data={campaigns}
                loading={loading}
                emptyTitle="Chưa có chiến dịch marketing nào"
            />

            <ConfirmDialog
                open={Boolean(deleteTarget)}
                title="Xác nhận xóa chiến dịch"
                description={`Xóa chiến dịch "${deleteTarget?.name}"?`}
                confirmText="Xóa"
                variant="danger"
                loading={saving}
                onConfirm={confirmDelete}
                onCancel={() => !saving && setDeleteTarget(null)}
            />
        </div>
    );
};

export default Campaigns;
