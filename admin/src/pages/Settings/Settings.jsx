import React, { useCallback, useEffect, useState } from "react";
import { toast } from "react-toastify";
import { adminApi } from "../../api/adminApi";
import { Button } from "../../components/ui";

const Settings = () => {
    const [settings, setSettings] = useState([]);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);

    const fetchSettings = useCallback(async () => {
        setLoading(true);
        try {
            const res = await adminApi.getSettings();
            if (res.data.success) setSettings(res.data.data || []);
        } catch {
            toast.error("Không thể tải cấu hình hệ thống");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        fetchSettings();
    }, [fetchSettings]);

    const handleValueChange = (key, value) => {
        setSettings((prev) =>
            prev.map((item) => (item.key === key ? { ...item, value } : item))
        );
    };

    const handleSaveAll = async (e) => {
        e.preventDefault();
        setSaving(true);
        try {
            const res = await adminApi.updateSettings(
                settings.map((s) => ({
                    key: s.key,
                    value: s.value,
                    description: s.description,
                }))
            );
            if (res.data.success) {
                setSettings(res.data.data || settings);
                toast.success("Lưu cấu hình hệ thống thành công!");
            }
        } catch (err) {
            toast.error(err.response?.data?.message || "Lưu cấu hình thất bại");
        } finally {
            setSaving(false);
        }
    };

    return (
        <div className="tm-page" style={{ maxWidth: 880 }}>
            <div className="tm-page-header">
                <div>
                    <h1 className="tm-page-title">Cài đặt Hệ thống (System Settings)</h1>
                    <p className="tm-page-subtitle">
                        Điều chỉnh phí giao hàng mặc định, tỷ lệ VAT, hotline và trạng thái vận hành toàn sàn
                    </p>
                </div>
            </div>

            {loading ? (
                <div className="tm-card" style={{ padding: 24 }}>
                    Đang tải cấu hình...
                </div>
            ) : (
                <form className="tm-card" style={{ padding: 24, display: "flex", flexDirection: "column", gap: 18 }} onSubmit={handleSaveAll}>
                    {settings.map((item) => (
                        <div
                            key={item.key}
                            style={{
                                display: "grid",
                                gridTemplateColumns: "minmax(0, 1fr) minmax(0, 260px)",
                                gap: 16,
                                alignItems: "center",
                                paddingBottom: 14,
                                borderBottom: "1px solid var(--tm-border-subtle)",
                            }}
                        >
                            <div>
                                <div style={{ fontWeight: 700, fontSize: 14 }}>{item.key}</div>
                                <div style={{ fontSize: 12.5, color: "var(--tm-text-muted)" }}>
                                    {item.description}
                                </div>
                            </div>
                            {item.key === "maintenance_mode" ? (
                                <select
                                    className="tm-select"
                                    value={String(item.value)}
                                    onChange={(e) => handleValueChange(item.key, e.target.value)}
                                >
                                    <option value="false">Hoạt động bình thường (false)</option>
                                    <option value="true">Bảo trì (true)</option>
                                </select>
                            ) : (
                                <input
                                    className="tm-input"
                                    value={item.value}
                                    onChange={(e) => handleValueChange(item.key, e.target.value)}
                                />
                            )}
                        </div>
                    ))}

                    <div style={{ display: "flex", justifyContent: "flex-end" }}>
                        <Button type="submit" disabled={saving}>
                            {saving ? "Đang lưu..." : "Lưu tất cả cấu hình"}
                        </Button>
                    </div>
                </form>
            )}
        </div>
    );
};

export default Settings;
