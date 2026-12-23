import React, {useEffect, useRef, useState} from 'react';
import {Link, useNavigate, useParams} from 'react-router-dom';
import {hubMessage} from '../services/api';
import {useSession} from '../session';
import ChatPanel from './ChatPanel';
import GuestForm from './GuestForm';
import Loading from './Loading';
import Page from './Page';

function LobbyRoom() {
    const {lobbyId} = useParams();
    const {username, connection, connectedCount} = useSession();
    const navigate = useNavigate();
    const [lobby, setLobby] = useState(null);
    const [messages, setMessages] = useState([]);
    const [joinError, setJoinError] = useState('');
    const [error, setError] = useState('');
    const [busy, setBusy] = useState(false);
    const [copied, setCopied] = useState(false);
    const started = useRef(false);

    useEffect(() => {
        if (!connection) return;
        const enterGame = (id) => {
            if (id !== lobbyId) return;
            started.current = true;
            navigate(`/game/${lobbyId}`, {replace: true});
        };
        const update = (changed) => changed.lobbyId === lobbyId && setLobby(changed);
        const addMessage = (from, message) => setMessages(list => [...list, {username: from, message}]);
        connection.on('LobbyUpdated', update);
        connection.on('GameStarted', enterGame);
        connection.on('ReceiveLobbyMessage', addMessage);
        connection.invoke('JoinLobby', lobbyId)
            .then(joined => joined.gameState === 'InProgress' ? enterGame(lobbyId) : setLobby(joined))
            .catch(err => setJoinError(hubMessage(err)));
        return () => {
            connection.off('LobbyUpdated', update);
            connection.off('GameStarted', enterGame);
            connection.off('ReceiveLobbyMessage', addMessage);
        };
    }, [connection, connectedCount, lobbyId, navigate]);

    useEffect(() => {
        if (!connection) return;
        return () => {
            if (!started.current) connection.invoke('LeaveLobby', lobbyId).catch(() => {});
        };
    }, [connection, lobbyId]);

    if (!username) return <Page className="centered"><GuestForm/></Page>;
    if (joinError) {
        return (
            <Page className="centered">
                <div className="card narrow">
                    <h1>Cannot join</h1>
                    <p>{joinError}</p>
                    <Link className="btn primary" to="/lobby">See open lobbies</Link>
                </div>
            </Page>
        );
    }
    if (!lobby) return <Page className="centered"><Loading>Joining the lobby…</Loading></Page>;

    const call = async (method, ...args) => {
        setError('');
        setBusy(true);
        try {
            await connection.invoke(method, lobbyId, ...args);
        } catch (err) {
            setError(hubMessage(err));
        }
        setBusy(false);
    };

    const copyLink = async () => {
        await navigator.clipboard.writeText(window.location.href);
        setCopied(true);
        setTimeout(() => setCopied(false), 2000);
    };

    const me = lobby.players.find(p => p.userName === username);
    const isOwner = me && me.userId === lobby.ownerId;
    const allReady = lobby.players.every(p => p.isReady);

    return (
        <Page className="column">
            <div className="heading">
                <h1>{lobby.name}</h1>
                <div className="buttons">
                    <button className="btn" onClick={copyLink}>{copied ? 'Link copied' : 'Copy invite link'}</button>
                    <Link className="btn" to="/lobby">Leave</Link>
                </div>
            </div>
            <div className="columns">
                <section className="card">
                    <h2>Players</h2>
                    <ul className="list">
                        {lobby.players.map(p => (
                            <li key={p.playerId}>
                                <span><strong>{p.userName}</strong>{p.userId === lobby.ownerId && <small>Host</small>}</span>
                                <span className={p.isReady ? 'badge ready' : 'badge'}>{p.isReady ? 'Ready' : 'Not ready'}</span>
                            </li>
                        ))}
                    </ul>
                    <div className="buttons">
                        <button className={me?.isReady ? 'btn' : 'btn primary'} disabled={busy} onClick={() => call('SetReady', !me?.isReady)}>
                            {me?.isReady ? 'Not ready' : 'I’m ready'}
                        </button>
                        {isOwner && <button className="btn primary" disabled={!allReady || busy} onClick={() => call('StartGame')}>Start game</button>}
                    </div>
                    <p className="aside">{!allReady ? 'The game can start once everyone is ready.'
                        : isOwner ? 'Everyone is ready.' : 'Waiting for the host to start.'}</p>
                    {error && <p className="error" role="alert">{error}</p>}
                </section>
                <ChatPanel messages={messages} onSend={(text) => call('SendLobbyMessage', text)}/>
            </div>
        </Page>
    );
}

export default LobbyRoom;
