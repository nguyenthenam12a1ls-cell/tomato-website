import React from 'react';

class ErrorBoundary extends React.Component {
    constructor(props) {
        super(props);
        this.state = { hasError: false, error: null };
    }

    static getDerivedStateFromError(error) {
        return { hasError: true, error };
    }

    componentDidCatch(error, errorInfo) {
        // Có thể gửi lỗi lên service như Sentry sau này
        console.error("App Error:", error, errorInfo);
    }

    render() {
        if (this.state.hasError) {
            return (
                <div style={{
                    minHeight: '100vh', display: 'flex', flexDirection: 'column',
                    alignItems: 'center', justifyContent: 'center', gap: '16px',
                    fontFamily: 'Inter, sans-serif', background: '#f9fafb'
                }}>
                    <div style={{ fontSize: '64px' }}>😵</div>
                    <h1 style={{ fontSize: '24px', fontWeight: '700', color: '#111' }}>
                        Có gì đó không ổn!
                    </h1>
                    <p style={{ color: '#6b7280', maxWidth: '400px', textAlign: 'center' }}>
                        Đã xảy ra lỗi không mong muốn. Hãy thử tải lại trang.
                    </p>
                    <button
                        onClick={() => window.location.reload()}
                        style={{
                            background: '#FF6B35', color: 'white', border: 'none',
                            padding: '12px 28px', borderRadius: '10px', fontWeight: '700',
                            fontSize: '15px', cursor: 'pointer'
                        }}
                    >
                        Tải lại trang
                    </button>
                </div>
            );
        }
        return this.props.children;
    }
}

export default ErrorBoundary;
