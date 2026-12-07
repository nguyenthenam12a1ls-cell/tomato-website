import React, { useState, useContext } from 'react';
import './Auth.css';
import { toast } from 'react-toastify';
import { StoreContext } from '../../context/StoreContext';
import { adminApi } from '../../api/adminApi';
import { assets } from '../../assets/assets';

const Auth = () => {
    const { setToken } = useContext(StoreContext);

    const [data, setData] = useState({
        email: "",
        password: ""
    });

    const onChangeHandler = (event) => {
        const { name, value } = event.target;
        setData((prev) => ({ ...prev, [name]: value }));
    };

    const onLogin = async (event) => {
        event.preventDefault();
        try {
            const response = await adminApi.login(data);
            if (response.data.success) {
                setToken(response.data.data || response.data.token);
            } else {
                toast.error(response.data.message);
            }
        } catch (error) {
            toast.error(error.response?.data?.message || "Đăng nhập thất bại, vui lòng thử lại.");
        }
    };

    return (
        <div className='auth'>
            <form className="auth-container" onSubmit={onLogin}>
                <div className="auth-header">
                    <img src={assets.logo} alt="Logo" />
                    <h2>Admin Portal Login</h2>
                </div>

                <div className="auth-inputs">
                    <input
                        name='email'
                        onChange={onChangeHandler}
                        value={data.email}
                        type="email"
                        placeholder='Admin Email'
                        required
                    />
                    <input
                        name='password'
                        onChange={onChangeHandler}
                        value={data.password}
                        type="password"
                        placeholder='Password'
                        required
                    />
                </div>

                <button type='submit' className='auth-submit-btn'>
                    Đăng nhập Quản trị
                </button>

                <p style={{ fontSize: '12px', color: '#6b7280', textAlign: 'center' }}>
                    Chỉ tài khoản có quyền Admin mới được phép truy cập hệ thống.
                </p>
            </form>
        </div>
    );
};

export default Auth;
