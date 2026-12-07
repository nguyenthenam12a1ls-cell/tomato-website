import React, { useEffect, useState } from 'react';
import { assets } from '../../assets/assets';
import { Link } from 'react-router-dom';
import { foodApi } from '../../api/foodApi';

const Footer = () => {
    const [footerSection, setFooterSection] = useState(null);
    const [hotline, setHotline] = useState('+84-1900-866-286');

    useEffect(() => {
        foodApi
            .getCmsSections()
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data)) {
                    const found = res.data.data.find((s) => s.sectionKey === 'footer');
                    if (found) setFooterSection(found);
                }
            })
            .catch(() => {});

        foodApi
            .getPublicSettings()
            .then((res) => {
                if (res.data.success && res.data.data?.supportHotline) {
                    setHotline(res.data.data.supportHotline);
                }
            })
            .catch(() => {});
    }, []);

    if (footerSection && footerSection.isVisible === false) {
        return null;
    }

    const cfg = footerSection?.config || {};
    const brandName = footerSection?.title || 'Tomato';
    const description =
        footerSection?.subtitle ||
        'Dịch vụ giao đồ ăn hàng đầu Việt Nam, kết nối hàng ngàn tinh hoa ẩm thực đến tận cửa nhà bạn.';
    const phone = cfg.phone || hotline;
    const email = cfg.email || 'contact@tomato.vn';
    const copyright = cfg.copyright || '© 2026 Tomato Food Delivery. All rights reserved.';

    return (
        <footer className="bg-surface-container-lowest border-t border-outline-variant/30 mt-20" id="footer">
            <div className="grid grid-cols-1 md:grid-cols-4 gap-gutter px-4 md:px-margin-desktop py-stack-xl max-w-container-max mx-auto">
                <div className="space-y-4">
                    <h3 className="text-headline-md font-headline-md font-extrabold text-primary">{brandName}</h3>
                    <p className="text-body-md text-on-surface-variant">{description}</p>
                    <div className="flex gap-4 pt-2">
                        <a
                            href={cfg.facebookUrl || 'https://facebook.com'}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="w-10 h-10 rounded-full bg-surface-container flex items-center justify-center text-primary hover:bg-primary hover:text-white transition-all"
                        >
                            <img src={assets.facebook_icon} alt="Facebook" className="w-5 h-5 opacity-80" />
                        </a>
                        <a
                            href={cfg.twitterUrl || 'https://twitter.com'}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="w-10 h-10 rounded-full bg-surface-container flex items-center justify-center text-primary hover:bg-primary hover:text-white transition-all"
                        >
                            <img src={assets.twitter_icon} alt="Twitter" className="w-5 h-5 opacity-80" />
                        </a>
                        <a
                            href={cfg.linkedinUrl || 'https://linkedin.com'}
                            target="_blank"
                            rel="noopener noreferrer"
                            className="w-10 h-10 rounded-full bg-surface-container flex items-center justify-center text-primary hover:bg-primary hover:text-white transition-all"
                        >
                            <img src={assets.linkedin_icon} alt="LinkedIn" className="w-5 h-5 opacity-80" />
                        </a>
                    </div>
                </div>

                <div>
                    <h4 className="font-bold text-secondary mb-4">Khám phá</h4>
                    <ul className="space-y-2 text-label-md text-on-surface-variant">
                        <li><Link to="/" className="hover:text-primary transition-colors">Thực đơn</Link></li>
                        <li><Link to="/restaurants" className="hover:text-primary transition-colors">Nhà hàng đối tác</Link></li>
                        <li><Link to="/partner-apply" className="hover:text-primary transition-colors">Đăng ký mở quán</Link></li>
                        <li><Link to="/vouchers" className="hover:text-primary transition-colors">Mã khuyến mãi</Link></li>
                        <li><Link to="/myorders" className="hover:text-primary transition-colors">Theo dõi đơn hàng</Link></li>
                    </ul>
                </div>

                <div>
                    <h4 className="font-bold text-secondary mb-4">Thông tin & Hỗ trợ</h4>
                    <ul className="space-y-2 text-label-md text-on-surface-variant">
                        <li><Link to="/about-us" className="hover:text-primary transition-colors">Về chúng tôi</Link></li>
                        <li><Link to="/delivery" className="hover:text-primary transition-colors">Chính sách vận chuyển</Link></li>
                        <li><Link to="/privacy-policy" className="hover:text-primary transition-colors">Chính sách bảo mật</Link></li>
                        <li><Link to="/faq" className="hover:text-primary transition-colors">Câu hỏi thường gặp (FAQ)</Link></li>
                        <li><Link to="/contact" className="hover:text-primary transition-colors">Liên hệ</Link></li>
                    </ul>
                </div>

                <div>
                    <h4 className="font-bold text-secondary mb-4">Liên hệ</h4>
                    <ul className="space-y-2 text-label-md text-on-surface-variant">
                        <li>
                            <a className="hover:text-primary transition-colors flex items-center gap-2" href={`tel:${phone}`}>
                                <span className="material-symbols-outlined text-[18px]">call</span> {phone}
                            </a>
                        </li>
                        <li>
                            <a className="hover:text-primary transition-colors flex items-center gap-2" href={`mailto:${email}`}>
                                <span className="material-symbols-outlined text-[18px]">mail</span> {email}
                            </a>
                        </li>
                    </ul>
                </div>
            </div>

            <div className="max-w-container-max mx-auto px-4 md:px-margin-desktop py-6 border-t border-outline-variant/30 text-center text-label-sm text-on-surface-variant">
                {copyright}
            </div>
        </footer>
    );
};

export default Footer;
