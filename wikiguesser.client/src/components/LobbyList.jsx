import React, {useEffect, useState} from 'react';
import {useNavigate} from 'react-router-dom';
import {api, hubMessage} from '../services/api';
import {useSession} from '../session';
import GuestForm from './GuestForm';
import Loading from './Loading';
import Page from './Page';

const isOpen = (lobby) => lobby.isActive && lobby.gameState === 'WaitingForPlayers';

function LobbyList() {
    const {username, connection, connectedCount} = useSession();
    const navigate = useNavigate();
    const [lobbies, setLobbies] = useState(null);
    const [name, setName] = useState('');
    const [error, setError] = useState('');

    useEffect(() => {
        if (!connection) return;
        const update = (lobby) => setLobbies(list => {
            const rest = (list ?? []).filter(l => l.lobbyId !== lobby.lobbyId);
            return isOpen(lobby) ? [...rest, lobby] : rest;
        });
        connection.on('LobbyUpdated', update);
        api('lobby').then(list => setLobbies(list.filter(isOpen))).catch(err => setError(err.message));
        return () => connection.off('LobbyUpdated', update);
    }, [connection, connectedCount]);

    if (!username) return <Page className="centered"><GuestForm/></Page>;

    const create = async (e) => {
        e.preventDefault();
        setError('');
        try {
            const lobby = await connection.invoke('CreateLobby', name.trim() || `${username}'s lobby`);
            navigate(`/lobby/${lobby.lobbyId}`);
        } catch (err) {
            setError(hubMessage(err));
        }
    };

    return (
        <Page className="column">
            <h1>Play with friends</h1>
            <form className="card row" onSubmit={create}>
                <label>
                    Lobby name
                    <input value={name} onChange={e => setName(e.target.value)} maxLength={40} placeholder={`${username}'s lobby`}/>
                </label>
                <button className="btn primary" disabled={!connection}>Create lobby</button>
            </form>
            {error && <p className="card error" role="alert">{error}</p>}
            <section className="card">
                <h2>Open lobbies</h2>
                {!lobbies ? <Loading>Connecting…</Loading> : lobbies.length === 0 ? (
                    <p>No open lobbies right now. Create one and send the link to your friends.</p>
                ) : (
                    <ul className="list">
                        {lobbies.map(lobby => (
                            <li key={lobby.lobbyId}>
                                <span><strong>{lobby.name}</strong>
                                    <small>{lobby.players.map(p => p.userName).join(', ')}</small></span>
                                <button className="btn" onClick={() => navigate(`/lobby/${lobby.lobbyId}`)}>Join</button>
                            </li>
                        ))}
                    </ul>
                )}
            </section>
        </Page>
    );
}

export default LobbyList;
