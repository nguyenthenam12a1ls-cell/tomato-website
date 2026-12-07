import React, { useState, useRef, useEffect } from 'react';
import './Chatbot.css';
import { assets } from '../../assets/assets';
import { faqData } from './faqData.js';
import { foodApi } from '../../api/foodApi.js';

const Chatbot = () => {
    const [isOpen, setIsOpen] = useState(false);
    const [quickFaqs, setQuickFaqs] = useState(faqData.slice(0, 5));
    const [messages, setMessages] = useState([
        { from: 'bot', text: 'Chào bạn! Tôi là trợ lý Tomato. Hãy nhập câu hỏi hoặc chọn chủ đề bên dưới nhé.' }
    ]);
    const [inputText, setInputText] = useState('');
    const [isLoading, setIsLoading] = useState(false);
    const messagesEndRef = useRef(null);

    useEffect(() => {
        foodApi
            .getCmsFaqs()
            .then((res) => {
                if (res.data.success && Array.isArray(res.data.data) && res.data.data.length > 0) {
                    setQuickFaqs(res.data.data.slice(0, 5));
                }
            })
            .catch(() => {});
    }, []);

    useEffect(() => {
        messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
    }, [messages]);

    const toggleChat = () => setIsOpen(!isOpen);

    const sendQuestion = async (questionText) => {
        const trimmed = String(questionText || '').trim();
        if (!trimmed || isLoading) return;

        setMessages((prev) => [...prev, { from: 'user', text: trimmed }]);
        setInputText('');
        setIsLoading(true);

        try {
            const res = await foodApi.askChatbot(trimmed);
            const reply = res.data?.data?.reply;
            if (reply) {
                setMessages((prev) => [...prev, { from: 'bot', text: reply }]);
                return;
            }
        } catch {
            // Fallback gracefully
        } finally {
            setIsLoading(false);
        }

        const matchedFaq = quickFaqs.find((item) => item.question === trimmed);
        const fallbackAnswer = matchedFaq
            ? matchedFaq.answer
            : 'Xin lỗi, kết nối đang gián đoạn. Bạn có thể chọn các câu hỏi gợi ý bên dưới để được hỗ trợ ngay.';
        setMessages((prev) => [...prev, { from: 'bot', text: fallbackAnswer }]);
    };

    const handleFormSubmit = (e) => {
        e.preventDefault();
        sendQuestion(inputText);
    };

    return (
        <div className="chatbot-container">
            {isOpen && (
                <div className="chatbot-window">
                    <div className="chatbot-header">
                        <p>Tomato Assistant</p>
                        <img src={assets.cross_icon} alt="Close" onClick={toggleChat} />
                    </div>

                    <div className="chatbot-messages">
                        {messages.map((msg, index) => (
                            <div key={index} className={`message ${msg.from}`}>
                                {msg.text}
                            </div>
                        ))}
                        {isLoading && <div className="message bot typing">...</div>}
                        <div ref={messagesEndRef} />
                    </div>

                    <div className="chatbot-options">
                        {quickFaqs.map((item, index) => (
                            <button
                                key={item.id ?? index}
                                type="button"
                                className="chatbot-option-btn"
                                onClick={() => sendQuestion(item.question)}
                                disabled={isLoading}
                            >
                                {item.question}
                            </button>
                        ))}
                    </div>

                    <form className="chatbot-input-row" onSubmit={handleFormSubmit}>
                        <input
                            type="text"
                            value={inputText}
                            onChange={(e) => setInputText(e.target.value)}
                            placeholder="Nhập câu hỏi của bạn..."
                            disabled={isLoading}
                        />
                        <button type="submit" disabled={isLoading || !inputText.trim()}>
                            Gửi
                        </button>
                    </form>
                </div>
            )}

            <div className="chatbot-bubble" onClick={toggleChat}>
                <img src={assets.chat_icon} alt="Chat" />
            </div>
        </div>
    );
};

export default Chatbot;
