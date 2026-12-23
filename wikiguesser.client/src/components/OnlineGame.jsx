import React, {useCallback, useEffect, useMemo, useRef, useState} from 'react';
import {Link, useParams} from 'react-router-dom';
import {hubMessage} from '../services/api';
import {useSession} from '../session';
import {formatDistance, formatNumber, toLatLng} from '../utils/geo';
import useSecondsLeft from '../utils/useSecondsLeft';
import Article from './Article';
import GameLayout, {formatTime, Stat} from './GameLayout';
import GuessMap from './GuessMap';
import Page from './Page';

const byScore = (a, b) => b.score - a.score;

// Draws whatever state the server sends; the server owns rounds, time and points
function OnlineGame() {
    const {lobbyId} = useParams();
    const {username, connection, connectedCount, online} = useSession();
    const [game, setGame] = useState(null);
    const [endsAt, setEndsAt] = useState(null);
    const [pin, setPin] = useState(null); // {round, lat, lng}
    const [error, setError] = useState('');
    const secondsLeft = useSecondsLeft(endsAt);

    useEffect(() => {
        if (!connection) return;
        let version = 0;
        const show = (state) => {
            if (state.lobbyId !== lobbyId || state.version < version) return;
            version = state.version;
            setGame(state);
            setEndsAt(state.phase === 'finished' ? null : Date.now() + state.secondsLeft * 1000);
        };
        connection.on('GameState', show);
        connection.invoke('JoinGame', lobbyId).then(show).catch(err => setError(hubMessage(err)));
        return () => connection.off('GameState', show);
    }, [connection, connectedCount, lobbyId]);

    // Tell the others not to wait for a player who left the page
    useEffect(() => {
        if (!connection) return;
        return () => {
            connection.invoke('LeaveGame', lobbyId).catch(() => {});
        };
    }, [connection, lobbyId]);

    const me = game?.players.find(p => p.userName === username);
    const playing = game?.phase === 'playing';
    const round = game?.round;
    const myGuess = me?.guess;
    const guess = useMemo(() => pin?.round === round ? pin
        : myGuess?.latitude != null ? {lat: myGuess.latitude, lng: myGuess.longitude} : null, [pin, round, myGuess]);
    const submitted = me?.submitted;

    const submit = useCallback(() => {
        connection.invoke('SubmitGuess', lobbyId, round, guess?.lat ?? null, guess?.lng ?? null).catch(() => {});
    }, [connection, lobbyId, round, guess]);

    const autoSubmitted = useRef(0);
    useEffect(() => {
        if (playing && !submitted && secondsLeft === 0 && autoSubmitted.current !== round) {
            autoSubmitted.current = round;
            submit();
        }
    }, [playing, submitted, secondsLeft, round, submit]);

    const others = useMemo(() => (game?.players ?? [])
        .filter(p => p.userName !== username && p.guess?.latitude != null)
        .map(p => ({lat: p.guess.latitude, lng: p.guess.longitude, label: p.userName})), [game, username]);
    const answer = useMemo(() => toLatLng(game?.answer), [game]);

    if (error || !username) {
        return (
            <Page className="centered">
                <div className="card narrow">
                    <h1>Game unavailable</h1>
                    <p>{error || 'Join the lobby first to play in this game.'}</p>
                    <Link className="btn primary" to="/lobby">Back to lobbies</Link>
                </div>
            </Page>
        );
    }
    if (!game) return <Page className="centered"><p className="notice">Joining the game…</p></Page>;

    const ranking = [...game.players].sort(byScore);

    if (game.phase === 'finished') {
        const tie = ranking.length > 1 && ranking[0].score === ranking[1].score;
        return (
            <Page className="centered">
                <div className="card summary">
                    <h1>{ranking.length === 1 ? `${formatNumber(ranking[0].score)} points`
                        : tie ? 'It’s a tie' : ranking[0].userName === username ? 'You won' : `${ranking[0].userName} won`}</h1>
                    <table>
                        <thead><tr><th>#</th><th>Player</th><th>Points</th></tr></thead>
                        <tbody>
                        {ranking.map((p, i) => (
                            <tr key={p.userName} className={p.userName === username ? 'me' : ''}>
                                <td>{i + 1}</td><td>{p.userName}</td><td>{formatNumber(p.score)}</td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                    <div className="buttons">
                        <Link className="btn primary" to="/lobby">Back to lobbies</Link>
                        <Link className="btn" to="/">Home</Link>
                    </div>
                </div>
            </Page>
        );
    }

    const waitingFor = game.players.filter(p => p.online && !p.submitted).length;

    return (
        <GameLayout
            stats={<>
                <Stat label="Round" value={`${round}/${game.totalRounds}`}/>
                <Stat label={playing ? 'Time' : 'Next in'} value={formatTime(secondsLeft)} urgent={playing && secondsLeft <= 10}/>
                <Stat label="Score" value={formatNumber(me?.score ?? 0)}/>
            </>}
            side={<>
                <Article title={game.articleName} summary={game.summary} weather={game.weather} localTime={game.timezone}/>
                <ol className="players">
                    {ranking.map(p => (
                        <li key={p.userName} className={p.online ? '' : 'offline'}>
                            <span>{p.userName}{p.userName === username && ' (you)'}</span>
                            <small>{!p.online ? 'Left' : playing ? (p.submitted ? 'Submitted' : 'Guessing')
                                : p.guess?.distance == null ? 'No guess' : `${formatDistance(p.guess.distance)}, +${formatNumber(p.guess.points)}`}</small>
                            <strong>{formatNumber(p.score)}</strong>
                        </li>
                    ))}
                </ol>
            </>}
            map={<GuessMap guess={guess} others={others} answer={answer}
                           onPick={playing && !submitted ? (p) => setPin({round, lat: p.lat, lng: p.lng}) : undefined}
                           answerLabel={answer && `${game.articleName}, ${answer.countryName}`}/>}
            actions={!online ? <p>Connection lost. Reconnecting…</p> : !playing ? (
                <p>
                    {me?.guess?.distance == null ? 'You did not place a pin.'
                        : <><strong>{formatDistance(me.guess.distance)}</strong> away, <strong>+{formatNumber(me.guess.points)}</strong> points.</>}
                    {' '}{round === game.totalRounds ? 'Final scores coming up.' : 'Next round coming up.'}
                </p>
            ) : submitted ? (
                <p>Guess submitted. Waiting for {waitingFor} {waitingFor === 1 ? 'player' : 'players'}.</p>
            ) : <>
                <p>{guess ? 'Click elsewhere to move your pin.' : 'Click the map to place your pin.'}</p>
                <button className="btn primary" onClick={submit} disabled={!guess}>Submit guess</button>
            </>}
        />
    );
}

export default OnlineGame;
