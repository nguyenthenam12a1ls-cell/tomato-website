import React from 'react';
import CmsPageRenderer from '../../components/CmsPageRenderer/CmsPageRenderer';

const Delivery = () => (
    <CmsPageRenderer
        slug="delivery"
        fallbackTitle="Chính sách Vận chuyển"
        fallbackSummary="Thông tin phạm vi phục vụ, thời gian giao dự kiến và biểu phí minh bạch."
        fallbackContent="Phí giao hàng tiêu chuẩn được hiển thị rõ ràng tại Giỏ hàng và Checkout."
    />
);

export default Delivery;
