import React, {useEffect, useRef, useState} from 'react';

function ChatPanel({messages, onSend}) {
    const [text, setText] = useState('');
    const list = useRef(null);

    useEffect(() => {
        list.current.scrollTop = list.current.scrollHeight;
    }, [messages]);

    const submit = async (e) => {
        e.preventDefault();
        if (!text.trim()) return;
        await onSend(text.trim());
        setText('');
    };

    return (
        <section className="card chat">
            <h2>Chat</h2>
            <div className="messages" ref={list} aria-live="polite">
                {messages.length === 0 && <p className="aside">No messages yet.</p>}
                {messages.map((m, i) => <p key={i}><strong>{m.username}</strong> {m.message}</p>)}
            </div>
            <form className="row" onSubmit={submit}>
                <input value={text} onChange={e => setText(e.target.value)} maxLength={500}
                       placeholder="Write a message" aria-label="Message"/>
                <button className="btn">Send</button>
            </form>
        </section>
    );
}

export default ChatPanel;
