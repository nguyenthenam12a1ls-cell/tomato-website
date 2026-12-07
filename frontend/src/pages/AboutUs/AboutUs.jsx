import React from 'react';
import CmsPageRenderer from '../../components/CmsPageRenderer/CmsPageRenderer';

const AboutUs = () => (
    <CmsPageRenderer
        slug="about-us"
        fallbackTitle="Về Chúng Tôi"
        fallbackSummary="Kết nối hương vị từ hàng trăm nhà hàng uy tín tới tận cửa nhà bạn."
        fallbackContent="Chào mừng bạn đến với Tomato Food Delivery."
    />
);

export default AboutUs;
