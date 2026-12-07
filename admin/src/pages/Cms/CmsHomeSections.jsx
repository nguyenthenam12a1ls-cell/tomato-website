import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Badge, Button, DataTable } from "../../components/ui";

const CmsHomeSections = () => {
    const [sections, setSections] = useState([]);
    const [loading, setLoading] = useState(true);
    const [editing, setEditing] = useState(null);
    const [saving, setSaving] = useState(false);

    const fetchSections = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.listCmsSections();
            if (res.data.success) setSections(res.data.data || []);
        } catch {
            toast.error("Không thể tải cấu hình Trang chủ");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchSections();
    }, [fetchSections]);

    const handleSeed = async () => {
        try {
            await adminApi.seedCms();
            toast.success("Đã đồng bộ cấu hình Trang chủ mặc định");
            fetchSections();
        } catch {
            toast.error("Đồng bộ thất bại");
        }
    };

    const toggleVisibility = async (section) => {
        try {
            const res = await adminApi.upsertCmsSection(section.sectionKey, {
                ...section,
                isVisible: !section.isVisible,
            });
            if (res.data.success) {
                toast.success("Cập nhật hiển thị thành công");
                fetchSections();
            }
        } catch {
            toast.error("Không thể cập nhật section");
        }
    };

    const moveSection = async (index, direction) => {
        const swapIdx = index + direction;
        if (swapIdx < 0 || swapIdx >= sections.length) return;
        const copy = [...sections];
        const temp = copy[index];
        copy[index] = copy[swapIdx];
        copy[swapIdx] = temp;
        const payload = copy.map((item, idx) => ({ id: item.id, orderIndex: idx + 1 }));
        try {
            const res = await adminApi.reorderCmsSections(payload);
            if (res.data.success) {
                toast.success("Đã cập nhật thứ tự hiển thị");
                setSections(res.data.data || []);
            }
        } catch {
            toast.error("Sắp xếp thất bại");
        }
    };

    const openEdit = (row) => {
        setEditing({
            sectionKey: row.sectionKey,
            title: row.title || "",
            subtitle: row.subtitle || "",
            isVisible: row.isVisible !== false,
            orderIndex: row.orderIndex ?? 0,
            configJsonText: JSON.stringify(row.config || {}, null, 2),
        });
    };

    const handleSaveEdit = async (e) => {
        e.preventDefault();
        if (!editing) return;
        let parsedConfig = {};
        try {
            parsedConfig = JSON.parse(editing.configJsonText || "{}");
        } catch {
            toast.error("Config JSON không đúng cú pháp JSON");
            return;
        }
        setSaving(true);
        try {
            const res = await adminApi.upsertCmsSection(editing.sectionKey, {
                title: editing.title,
                subtitle: editing.subtitle,
                isVisible: editing.isVisible,
                orderIndex: Number(editing.orderIndex) || 0,
                config: parsedConfig,
            });
            if (res.data.success) {
                toast.success("Lưu cấu hình section thành công!");
                setEditing(null);
                fetchSections();
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu thất bại");
        } finally {
            setSaving(false);
        }
    };

    const columns = [
        {
            key: "orderIndex",
            label: "Thứ tự",
            render: (row) => <strong>#{row.orderIndex}</strong>,
        },
        {
            key: "sectionKey",
            label: "Section Key",
            render: (row) => <Badge variant="info">{row.sectionKey}</Badge>,
        },
        {
            key: "title",
            label: "Tiêu đề & Mô tả",
            render: (row) => (
                <div>
                    <div style={{ fontWeight: 700 }}>{row.title || "—"}</div>
                    <div style={{ fontSize: 12, color: "var(--tm-text-muted)", maxWidth: 340 }}>
                        {row.subtitle || "Không có phụ đề"}
                    </div>
                </div>
            ),
        },
        {
            key: "isVisible",
            label: "Hiển thị",
            render: (row) => (
                <Badge variant={row.isVisible ? "success" : "neutral"}>
                    {row.isVisible ? "Đang hiện" : "Đang ẩn"}
                </Badge>
            ),
        },
        {
            key: "actions",
            label: "Sắp xếp & Chỉnh sửa",
            align: "right",
            render: (row) => {
                const idx = sections.findIndex((s) => s.id === row.id);
                return (
                    <div style={{ display: "flex", justifyContent: "flex-end", gap: 6 }}>
                        <Button size="sm" variant="outline" disabled={idx <= 0} onClick={() => moveSection(idx, -1)}>
                            ↑
                        </Button>
                        <Button size="sm" variant="outline" disabled={idx === sections.length - 1} onClick={() => moveSection(idx, 1)}>
                            ↓
                        </Button>
                        <Button size="sm" variant="outline" onClick={() => toggleVisibility(row)}>
                            {row.isVisible ? "Ẩn" : "Hiện"}
                        </Button>
                        <Button size="sm" variant="secondary" onClick={() => openEdit(row)}>
                            Sửa
                        </Button>
                    </div>
                );
            },
        },
    ];

    return (
        <div className="tm-page">
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Bố cục Trang chủ, Hero & Footer CMS</h1>
                    <p className="tm-page-subtitle">
                        Quản lý tiêu đề, thông điệp Hero/Footer, ẩn/hiện và thứ tự từng section trên Trang chủ
                    </p>
                </div>
                <Button variant="outline" onClick={handleSeed}>
                    Khởi tạo dữ liệu CMS mặc định
                </Button>
            </div>

            <DataTable
                columns={columns}
                data={sections}
                loading={loading}
                emptyTitle="Chưa có section nào trong database"
                emptyDescription="Nhấn 'Khởi tạo dữ liệu CMS mặc định' để nạp 9 section chuẩn."
            />

            {editing && (
                <div className="tm-dialog-backdrop" onClick={() => !saving && setEditing(null)}>
                    <form
                        className="tm-modal-card"
                        onSubmit={handleSaveEdit}
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="tm-modal-header">
                            <h3 style={{ fontWeight: 800 }}>Chỉnh sửa section: {editing.sectionKey}</h3>
                            <Button type="button" size="sm" variant="outline" onClick={() => setEditing(null)}>
                                Đóng
                            </Button>
                        </div>
                        <div className="tm-modal-body">
                            <div className="tm-form-grid">
                                <div className="tm-field">
                                    <label>Tiêu đề hiển thị</label>
                                    <input
                                        className="tm-input"
                                        value={editing.title}
                                        onChange={(e) => setEditing({ ...editing, title: e.target.value })}
                                    />
                                </div>
                                <div className="tm-field">
                                    <label>Thứ tự (orderIndex)</label>
                                    <input
                                        type="number"
                                        className="tm-input"
                                        value={editing.orderIndex}
                                        onChange={(e) => setEditing({ ...editing, orderIndex: e.target.value })}
                                    />
                                </div>
                            </div>
                            <div className="tm-field">
                                <label>Phụ đề / Mô tả ngắn</label>
                                <textarea
                                    className="tm-textarea"
                                    rows={2}
                                    value={editing.subtitle}
                                    onChange={(e) => setEditing({ ...editing, subtitle: e.target.value })}
                                />
                            </div>
                            <div className="tm-field">
                                <label>Cấu hình nâng cao (JSON — Hero CTA/Badges/Images hoặc Footer Contact)</label>
                                <textarea
                                    className="tm-textarea"
                                    rows={7}
                                    style={{ fontFamily: "monospace", fontSize: 12.5 }}
                                    value={editing.configJsonText}
                                    onChange={(e) => setEditing({ ...editing, configJsonText: e.target.value })}
                                />
                            </div>
                        </div>
                        <div className="tm-modal-footer">
                            <Button type="button" variant="outline" onClick={() => setEditing(null)}>
                                Hủy
                            </Button>
                            <Button type="submit" disabled={saving}>
                                {saving ? "Đang lưu..." : "Lưu thay đổi"}
                            </Button>
                        </div>
                    </form>
                </div>
            )}
        </div>
    );
};

export default CmsHomeSections;
