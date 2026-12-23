import React, {useCallback, useEffect, useRef, useState} from 'react';
import {Link} from 'react-router-dom';
import {api} from '../services/api';
import {distanceKm, formatDistance, formatNumber, pointsFor, toLatLng} from '../utils/geo';
import useSecondsLeft from '../utils/useSecondsLeft';
import Article from './Article';
import GameLayout, {formatTime, Stat} from './GameLayout';
import GuessMap from './GuessMap';
import Loading from './Loading';
import Page from './Page';

const ROUNDS = 5;
const ROUND_MS = 60000;

function SoloGame() {
    const [round, setRound] = useState(1);
    const [phase, setPhase] = useState('loading'); // loading, playing, result, finished, error
    const [article, setArticle] = useState(null);
    const [guess, setGuess] = useState(null);
    const [endsAt, setEndsAt] = useState(null);
    const [results, setResults] = useState([]);
    const [error, setError] = useState('');
    const [loadCount, setLoadCount] = useState(0); // changes to load another article
    const played = useRef(new Set());
    const secondsLeft = useSecondsLeft(endsAt);

    useEffect(() => {
        let cancelled = false;
        (async () => {
            try {
                let next;
                for (let i = 0; i < 4; i++) {
                    next = await api('wikipedia/randomArticle');
                    if (!played.current.has(next.articleName)) break;
                }
                if (cancelled) return;
                played.current.add(next.articleName);
                setArticle({...next, location: toLatLng(next.location)});
                setPhase('playing');
                setEndsAt(Date.now() + ROUND_MS);
            } catch (err) {
                if (cancelled) return;
                setError(err.message);
                setPhase('error');
            }
        })();
        return () => {
            cancelled = true;
        };
    }, [loadCount]);

    const load = () => {
        setPhase('loading');
        setGuess(null);
        setArticle(null);
        setLoadCount(count => count + 1);
    };

    const submit = useCallback(() => {
        const distance = guess && distanceKm(guess, article.location);
        setResults(list => [...list, {
            name: article.articleName,
            country: article.location.countryName,
            distance,
            points: guess ? pointsFor(distance) : 0
        }]);
        setEndsAt(null);
        setPhase('result');
    }, [guess, article]);

    useEffect(() => {
        if (phase === 'playing' && secondsLeft === 0) submit();
    }, [phase, secondsLeft, submit]);

    const next = () => {
        if (round === ROUNDS) return setPhase('finished');
        setRound(round + 1);
        load();
    };

    const restart = () => {
        setResults([]);
        setRound(1);
        load();
    };

    const total = results.reduce((sum, r) => sum + r.points, 0);

    if (phase === 'finished') {
        return (
            <Page className="centered">
                <div className="card summary">
                    <h1>{formatNumber(total)} points</h1>
                    <p>out of {formatNumber(ROUNDS * 10000)}</p>
                    <table>
                        <thead><tr><th>City</th><th>Distance</th><th>Points</th></tr></thead>
                        <tbody>
                        {results.map(r => (
                            <tr key={r.name}>
                                <td>{r.name}, {r.country}</td>
                                <td>{r.distance == null ? 'No guess' : formatDistance(r.distance)}</td>
                                <td>{formatNumber(r.points)}</td>
                            </tr>
                        ))}
                        </tbody>
                    </table>
                    <div className="buttons">
                        <button className="btn primary" onClick={restart}>Play again</button>
                        <Link className="btn" to="/">Home</Link>
                    </div>
                </div>
            </Page>
        );
    }

    const last = results[results.length - 1];
    const answer = phase === 'result' ? article.location : null;

    return (
        <GameLayout
            stats={<>
                <Stat label="Round" value={`${round}/${ROUNDS}`}/>
                <Stat label="Time" value={formatTime(secondsLeft)} urgent={secondsLeft != null && secondsLeft <= 10}/>
                <Stat label="Score" value={formatNumber(total)}/>
            </>}
            side={
                phase === 'error' ? <div className="notice"><p>{error}</p><button className="btn primary" onClick={load}>Try again</button></div>
                    : article ? <Article title={article.articleName} summary={article.summary} weather={article.weather} localTime={article.timezone}/>
                        : <Loading>Opening an article…</Loading>
            }
            map={<GuessMap guess={guess} onPick={phase === 'playing' ? setGuess : undefined}
                           answer={answer} answerLabel={answer && `${article.articleName}, ${answer.countryName}`}/>}
            actions={phase === 'result' ? <>
                <p>
                    {last.distance == null ? 'Time ran out before you placed a pin.'
                        : <><strong>{formatDistance(last.distance)}</strong> away, <strong>+{formatNumber(last.points)}</strong> points</>}
                </p>
                <button className="btn primary" onClick={next} autoFocus>{round === ROUNDS ? 'See results' : 'Next round'}</button>
            </> : <>
                <p>{guess ? 'Click elsewhere to move your pin.' : 'Click the map to place your pin.'}</p>
                <button className="btn primary" onClick={submit} disabled={phase !== 'playing' || !guess}>Submit guess</button>
            </>}
        />
    );
}

export default SoloGame;
