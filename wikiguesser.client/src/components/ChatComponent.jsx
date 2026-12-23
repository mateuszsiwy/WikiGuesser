import React, {useEffect, useState} from 'react';
import createSignalRConnection from '../services/signalRService';
import {useSession} from '../session';
import ChatPanel from './ChatPanel';
import GuestForm from './GuestForm';
import Page from './Page';

function ChatComponent() {
    const {username} = useSession();
    const [connection, setConnection] = useState(null);
    const [messages, setMessages] = useState([]);

    useEffect(() => {
        if (!username) return;
        const hub = createSignalRConnection('chatHub', localStorage.getItem('token'));
        hub.on('ReceiveMessage', (from, message) => setMessages(list => [...list, {username: from, message}]));
        hub.start().then(() => setConnection(hub)).catch(err => console.error('Chat connection failed:', err));
        return () => {
            hub.stop();
        };
    }, [username]);

    if (!username) return <Page className="centered"><GuestForm/></Page>;
    return (
        <Page className="column">
            <ChatPanel messages={messages}
                       onSend={(text) => connection?.invoke('SendMessageToChat', 'Global', text)}/>
        </Page>
    );
}

export default ChatComponent;
