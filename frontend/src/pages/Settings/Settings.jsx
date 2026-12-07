import React, { useContext, useEffect, useState } from 'react';
import ProfileSidebar from '../../components/ProfileSidebar/ProfileSidebar';
import { userApi } from '../../api/userApi';
import { foodApi } from '../../api/foodApi';
import { AuthContext } from '../../Context/AuthContext';
import { toast } from 'react-toastify';

const COMMON_ALLERGENS = ['tôm', 'hải sản', 'đậu phộng', 'sữa', 'trứng', 'gluten'];
const DIET_OPTIONS = [
    { id: 'healthy', label: 'Healthy / Ít dầu mỡ' },
    { id: 'high-protein', label: 'Giàu đạm (High Protein)' },
    { id: 'low-carb', label: 'Ít tinh bột (Low Carb)' },
    { id: 'clean', label: 'Eat Clean' },
];

const Settings = () => {
    const { token } = useContext(AuthContext);

    const [currentPassword, setCurrentPassword] = useState('');
    const [newPassword, setNewPassword] = useState('');
    const [confirmPassword, setConfirmPassword] = useState('');
    const [isLoading, setIsLoading] = useState(false);

    const [taste, setTaste] = useState({
        spicyTolerance: 1,
        isVegetarian: false,
        dislikedIngredientsText: '',
        allergens: [],
        preferredDiets: [],
    });
    const [savingTaste, setSavingTaste] = useState(false);

    useEffect(() => {
        if (!token) return;
        foodApi
            .getTastePreference()
            .then((res) => {
                if (res.data.success && res.data.data) {
                    const p = res.data.data;
                    setTaste({
                        spicyTolerance: p.spicyTolerance ?? 1,
                        isVegetarian: Boolean(p.isVegetarian),
                        dislikedIngredientsText: (p.dislikedIngredients || []).join(', '),
                        allergens: p.allergens || [],
                        preferredDiets: p.preferredDiets || [],
                    });
                }
            })
            .catch(() => {});
    }, [token]);

    const handleSubmit = async (e) => {
        e.preventDefault();

        if (newPassword !== confirmPassword) {
            toast.error('Mật khẩu mới không khớp!');
            return;
        }
        if (newPassword.length < 8) {
            toast.error('Mật khẩu mới phải có ít nhất 8 ký tự!');
            return;
        }

        setIsLoading(true);
        try {
            const res = await userApi.changePassword(currentPassword, newPassword);
            if (res.data.success) {
                toast.success(res.data.message || 'Đổi mật khẩu thành công!');
                setCurrentPassword('');
                setNewPassword('');
                setConfirmPassword('');
            } else {
                toast.error(res.data.message);
            }
        } catch (error) {
            toast.error(error.response?.data?.message || 'Đã xảy ra lỗi khi đổi mật khẩu');
        } finally {
            setIsLoading(false);
        }
    };

    const toggleListValue = (field, value) => {
        setTaste((prev) => {
            const exists = prev[field].includes(value);
            return {
                ...prev,
                [field]: exists ? prev[field].filter((x) => x !== value) : [...prev[field], value],
            };
        });
    };

    const handleSaveTaste = async (e) => {
        e.preventDefault();
        setSavingTaste(true);
        try {
            const payload = {
                spicyTolerance: Number(taste.spicyTolerance),
                isVegetarian: taste.isVegetarian,
                dislikedIngredients: taste.dislikedIngredientsText
                    .split(',')
                    .map((s) => s.trim())
                    .filter(Boolean),
                allergens: taste.allergens,
                preferredDiets: taste.preferredDiets,
            };
            const res = await foodApi.updateTastePreference(payload);
            if (res.data.success) {
                toast.success('Đã lưu hồ sơ khẩu vị cá nhân!');
            }
        } catch (err) {
            toast.error(err.response?.data?.message || 'Không thể lưu khẩu vị');
        } finally {
            setSavingTaste(false);
        }
    };

    return (
        <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg flex flex-col md:flex-row gap-gutter mt-20 min-h-[calc(100vh-160px)]">
            <ProfileSidebar />

            <main className="flex-grow flex flex-col gap-stack-lg w-full">
                {/* Taste Preference Section */}
                <div className="bg-surface-container-lowest rounded-xl shadow-sm border border-surface-variant overflow-hidden">
                    <div className="p-stack-lg border-b border-surface-variant bg-surface-container-low">
                        <h1 className="font-headline-lg text-[26px] md:text-headline-lg text-on-surface font-bold">
                            Khẩu vị & Dị ứng cá nhân
                        </h1>
                        <p className="text-on-surface-variant mt-1 font-body-md">
                            Tomato tự động lọc bỏ món gây dị ứng và ưu tiên gợi ý món hợp khẩu vị của bạn.
                        </p>
                    </div>

                    <form onSubmit={handleSaveTaste} className="p-stack-lg space-y-6">
                        <div className="grid sm:grid-cols-2 gap-6">
                            <div>
                                <label className="font-label-md text-on-surface font-bold block mb-2">
                                    Mức độ ăn cay
                                </label>
                                <select
                                    value={taste.spicyTolerance}
                                    onChange={(e) =>
                                        setTaste((prev) => ({
                                            ...prev,
                                            spicyTolerance: Number(e.target.value),
                                        }))
                                    }
                                    className="w-full h-11 px-4 rounded-lg border border-outline-variant bg-white text-on-surface"
                                >
                                    <option value={0}>0 — Không ăn cay</option>
                                    <option value={1}>1 — Cay nhẹ</option>
                                    <option value={2}>2 — Cay vừa</option>
                                    <option value={3}>3 — Rất cay</option>
                                </select>
                            </div>

                            <div className="flex items-end">
                                <label className="flex items-center gap-3 p-3 rounded-lg border border-outline-variant bg-surface-container-low w-full cursor-pointer">
                                    <input
                                        type="checkbox"
                                        checked={taste.isVegetarian}
                                        onChange={(e) =>
                                            setTaste((prev) => ({
                                                ...prev,
                                                isVegetarian: e.target.checked,
                                            }))
                                        }
                                        className="w-4 h-4 accent-primary"
                                    />
                                    <span className="font-label-md font-semibold text-on-surface">
                                        Chỉ gợi ý món chay (Vegetarian)
                                    </span>
                                </label>
                            </div>
                        </div>

                        <div>
                            <label className="font-label-md text-on-surface font-bold block mb-2">
                                Thành phần cần tránh / Dị ứng
                            </label>
                            <div className="flex flex-wrap gap-2">
                                {COMMON_ALLERGENS.map((item) => {
                                    const active = taste.allergens.includes(item);
                                    return (
                                        <button
                                            key={item}
                                            type="button"
                                            onClick={() => toggleListValue('allergens', item)}
                                            className={`px-3.5 py-1.5 rounded-full text-sm font-semibold border transition-colors ${
                                                active
                                                    ? 'bg-primary text-white border-primary'
                                                    : 'bg-white text-on-surface-variant border-outline-variant'
                                            }`}
                                        >
                                            {item}
                                        </button>
                                    );
                                })}
                            </div>
                        </div>

                        <div>
                            <label className="font-label-md text-on-surface font-bold block mb-2">
                                Chế độ ăn ưu tiên
                            </label>
                            <div className="flex flex-wrap gap-2">
                                {DIET_OPTIONS.map((opt) => {
                                    const active = taste.preferredDiets.includes(opt.id);
                                    return (
                                        <button
                                            key={opt.id}
                                            type="button"
                                            onClick={() => toggleListValue('preferredDiets', opt.id)}
                                            className={`px-3.5 py-1.5 rounded-full text-sm font-semibold border transition-colors ${
                                                active
                                                    ? 'bg-emerald-600 text-white border-emerald-600'
                                                    : 'bg-white text-on-surface-variant border-outline-variant'
                                            }`}
                                        >
                                            {opt.label}
                                        </button>
                                    );
                                })}
                            </div>
                        </div>

                        <div>
                            <label className="font-label-md text-on-surface font-bold block mb-2">
                                Nguyên liệu không thích (cách nhau bởi dấu phẩy)
                            </label>
                            <input
                                type="text"
                                className="w-full h-11 px-4 rounded-lg border border-outline-variant outline-none focus:border-primary"
                                placeholder="VD: hành, ngò rí, mắm tôm"
                                value={taste.dislikedIngredientsText}
                                onChange={(e) =>
                                    setTaste((prev) => ({
                                        ...prev,
                                        dislikedIngredientsText: e.target.value,
                                    }))
                                }
                            />
                        </div>

                        <button
                            type="submit"
                            disabled={savingTaste}
                            className="bg-primary text-on-primary px-6 py-3 rounded-xl font-bold text-label-md shadow-sm hover:bg-primary-container transition-colors disabled:opacity-60"
                        >
                            {savingTaste ? 'Đang lưu...' : 'Lưu hồ sơ khẩu vị'}
                        </button>
                    </form>
                </div>

                {/* Change Password Section */}
                <div className="bg-surface-container-lowest rounded-xl shadow-sm border border-surface-variant overflow-hidden">
                    <div className="p-stack-lg border-b border-surface-variant bg-surface-container-low">
                        <h2 className="font-headline-md text-[22px] text-on-surface font-bold">
                            Bảo mật & Đổi mật khẩu
                        </h2>
                        <p className="text-on-surface-variant mt-1 font-body-md">
                            Quản lý bảo mật tài khoản của bạn.
                        </p>
                    </div>

                    <div className="p-stack-lg">
                        <form onSubmit={handleSubmit} className="max-w-md space-y-4">
                            <div className="space-y-2">
                                <label className="font-label-md text-on-surface-variant font-bold">
                                    Mật khẩu hiện tại
                                </label>
                                <input
                                    className="w-full h-12 px-4 rounded-lg border border-outline-variant focus:border-primary focus:ring-1 focus:ring-primary outline-none text-on-surface transition-colors"
                                    type="password"
                                    value={currentPassword}
                                    onChange={(e) => setCurrentPassword(e.target.value)}
                                    required
                                    placeholder="••••••••"
                                />
                            </div>
                            <div className="space-y-2">
                                <label className="font-label-md text-on-surface-variant font-bold">
                                    Mật khẩu mới
                                </label>
                                <input
                                    className="w-full h-12 px-4 rounded-lg border border-outline-variant focus:border-primary focus:ring-1 focus:ring-primary outline-none text-on-surface transition-colors"
                                    type="password"
                                    value={newPassword}
                                    onChange={(e) => setNewPassword(e.target.value)}
                                    required
                                    placeholder="••••••••"
                                />
                            </div>
                            <div className="space-y-2">
                                <label className="font-label-md text-on-surface-variant font-bold">
                                    Xác nhận mật khẩu mới
                                </label>
                                <input
                                    className="w-full h-12 px-4 rounded-lg border border-outline-variant focus:border-primary focus:ring-1 focus:ring-primary outline-none text-on-surface transition-colors"
                                    type="password"
                                    value={confirmPassword}
                                    onChange={(e) => setConfirmPassword(e.target.value)}
                                    required
                                    placeholder="••••••••"
                                />
                            </div>

                            <button
                                type="submit"
                                disabled={isLoading}
                                className="mt-4 bg-primary text-on-primary px-8 py-3 rounded-xl font-bold text-label-md shadow-md hover:bg-primary-container transition-all duration-200 disabled:opacity-70 disabled:cursor-not-allowed"
                            >
                                {isLoading ? 'Đang xử lý...' : 'Lưu mật khẩu mới'}
                            </button>
                        </form>
                    </div>
                </div>
            </main>
        </div>
    );
};

export default Settings;
