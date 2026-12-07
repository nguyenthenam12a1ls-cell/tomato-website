import React from 'react';
import CmsPageRenderer from '../../components/CmsPageRenderer/CmsPageRenderer';

const PrivacyPolicy = () => (
    <CmsPageRenderer
        slug="privacy-policy"
        fallbackTitle="Chính sách pháp lý & Bảo mật"
        fallbackSummary="Cam kết bảo vệ quyền riêng tư và dữ liệu cá nhân trên nền tảng Tomato."
        fallbackContent="Dữ liệu đơn hàng và thông tin cá nhân của bạn được bảo mật tuyệt đối."
    />
);

export default PrivacyPolicy;
