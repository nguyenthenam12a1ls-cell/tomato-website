import React, { useContext, useState } from 'react';
import { AuthContext } from '../../Context/AuthContext';
import axios from 'axios';
import ProfileSidebar from '../../components/ProfileSidebar/ProfileSidebar';
import { toast } from 'react-toastify';

const Settings = () => {
    const { url, token } = useContext(AuthContext);
    const [currentPassword, setCurrentPassword] = useState('');
    const [newPassword, setNewPassword] = useState('');
    const [confirmPassword, setConfirmPassword] = useState('');
    const [isLoading, setIsLoading] = useState(false);

    const handleSubmit = async (e) => {
        e.preventDefault();
        
        if (newPassword !== confirmPassword) {
            toast.error("Mật khẩu mới không khớp!");
            return;
        }
        if (newPassword.length < 8) {
            toast.error("Mật khẩu mới phải có ít nhất 8 ký tự!");
            return;
        }

        setIsLoading(true);
        try {
            const res = await axios.post(
                url + "/api/user/change-password",
                { currentPassword, newPassword },
                { headers: { token } }
            );
            
            if (res.data.success) {
                toast.success(res.data.message || "Đổi mật khẩu thành công!");
                setCurrentPassword('');
                setNewPassword('');
                setConfirmPassword('');
            } else {
                toast.error(res.data.message);
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Đã xảy ra lỗi khi đổi mật khẩu");
        } finally {
            setIsLoading(false);
        }
    };

    return (
        <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-stack-lg flex flex-col md:flex-row gap-gutter mt-20 min-h-[calc(100vh-160px)]">
            <ProfileSidebar />
            
            <main className="flex-grow flex flex-col gap-stack-lg w-full">
                <div className="bg-surface-container-lowest rounded-xl shadow-sm border border-surface-variant overflow-hidden">
                    <div className="p-stack-lg border-b border-surface-variant bg-surface-container-low">
                        <h1 className="font-headline-lg text-[28px] md:text-headline-lg text-on-surface font-bold">Cài đặt tài khoản</h1>
                        <p className="text-on-surface-variant mt-2 font-body-md">Quản lý bảo mật và mật khẩu của bạn.</p>
                    </div>

                    <div className="p-stack-lg">
                        <h3 className="font-headline-md text-on-surface mb-stack-md font-bold text-[20px]">Đổi mật khẩu</h3>
                        <form onSubmit={handleSubmit} className="max-w-md space-y-4">
                            <div className="space-y-2">
                                <label className="font-label-md text-on-surface-variant font-bold">Mật khẩu hiện tại</label>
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
                                <label className="font-label-md text-on-surface-variant font-bold">Mật khẩu mới</label>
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
                                <label className="font-label-md text-on-surface-variant font-bold">Xác nhận mật khẩu mới</label>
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
                                className="mt-4 bg-primary text-on-primary px-8 py-3 rounded-xl font-bold text-label-md shadow-md hover:bg-primary-container hover:scale-105 transition-all duration-200 disabled:opacity-70 disabled:cursor-not-allowed"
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
