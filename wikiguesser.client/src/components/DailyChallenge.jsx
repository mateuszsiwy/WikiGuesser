import React, {useEffect, useMemo, useState} from 'react';
import {Link} from 'react-router-dom';
import {api} from '../services/api';
import {distanceKm, formatDistance, formatNumber, toLatLng} from '../utils/geo';
import {redact} from './Article';
import GameLayout, {Stat} from './GameLayout';
import GuessMap from './GuessMap';
import Loading from './Loading';

const MAX_GUESSES = 7;
const HINTS = 5;
const WIN_KM = 50;
const STORAGE_KEY = 'daily';
const today = () => new Date().toISOString().slice(0, 10); // the city changes at midnight UTC

function restore() {
    try {
        const saved = JSON.parse(localStorage.getItem(STORAGE_KEY));
        if (saved?.day === today()) return saved;
    } catch {
        // Start over when the saved game is unreadable
    }
    return {day: today(), guesses: [], hints: []};
}

function Hint({type, content}) {
    switch (type) {
        case 'Weather':
            return <><h3>Weather</h3><p>{content.current?.tempC} °C, local time {content.location?.localTime?.split(' ')[1]}</p></>;
        case 'Population':
            return <><h3>Population</h3><p>{Number(content) ? formatNumber(content) : 'Unknown'}</p></>;
        case 'Landmarks':
            return <><h3>Notable places</h3>{content?.length
                ? <ul>{content.map(name => <li key={name} dangerouslySetInnerHTML={{__html: redact(escapeHtml(name))}}/>)}</ul>
                : <p>None found for this city.</p>}</>;
        case 'History':
            return <><h3>From the article</h3><div dangerouslySetInnerHTML={{__html: redact(content)}}/></>;
        case 'ImageClue':
            return <><h3>Photo</h3>{content ? <img src={content} alt="The mystery city"/> : <p>No photo for this city.</p>}</>;
        default:
            return null;
    }
}

const escapeHtml = (text) => text.replace(/[&<>"]/g, c => `&#${c.charCodeAt(0)};`);

const square = (km) => km < WIN_KM ? '🟩' : km < 500 ? '🟨' : km < 2500 ? '🟧' : '🟥';

// Shows how close the guesses were, but not where they were or which city it is
function resultText({day, guesses}, won) {
    const [, month, date] = day.split('-');
    return [
        `WikiGuesser ${date}.${month} – ${won ? guesses.length : 'X'}/${MAX_GUESSES}`,
        ...guesses.map(g => `${square(g.distance)} ${formatDistance(g.distance)}`),
        `${window.location.origin}/daily`
    ].join('\n');
}

function ShareButton({text}) {
    const [label, setLabel] = useState('Share result');

    const share = async () => {
        // Phones get the system share sheet, computers a copy to paste
        if (navigator.share && window.matchMedia('(pointer: coarse)').matches) {
            try {
                await navigator.share({text});
                return;
            } catch (err) {
                if (err.name === 'AbortError') return; // closed by the player
            }
        }
        try {
            await navigator.clipboard.writeText(text);
            setLabel('Result copied');
        } catch {
            setLabel('Could not copy');
        }
        setTimeout(() => setLabel('Share result'), 2000);
    };

    return <button className="btn primary" onClick={share}><span aria-live="polite">{label}</span></button>;
}

function DailyChallenge() {
    const [game, setGame] = useState(restore);
    const [target, setTarget] = useState(null);
    const [pin, setPin] = useState(null);
    const [error, setError] = useState('');
    const [hintError, setHintError] = useState('');
    const [attempt, setAttempt] = useState(0); // changes to retry loading

    const {guesses, hints} = game;
    const lastGuess = guesses[guesses.length - 1];
    const won = lastGuess != null && lastGuess.distance < WIN_KM;
    const over = won || guesses.length >= MAX_GUESSES;

    useEffect(() => localStorage.setItem(STORAGE_KEY, JSON.stringify(game)), [game]);

    useEffect(() => {
        let cancelled = false;
        (async () => {
            try {
                setError('');
                const city = await api('wikipedia/daily');
                const location = toLatLng(await api(`wikipedia/location/${encodeURIComponent(city)}`));
                if (!cancelled) setTarget({city, ...location});
            } catch (err) {
                if (!cancelled) setError(err.message);
            }
        })();
        return () => {
            cancelled = true;
        };
    }, [attempt]);

    // One hint per miss
    const wantedHints = over ? hints.length : Math.min(guesses.length, HINTS);
    const city = target?.city;
    useEffect(() => {
        if (!city || hints.length >= wantedHints) return;
        let cancelled = false;
        setHintError('');
        api(`wikipedia/daily/${encodeURIComponent(city)}/hint/${hints.length + 1}`)
            .then(hint => !cancelled && setGame(g => ({...g, hints: [...g.hints, hint]})))
            .catch(err => !cancelled && setHintError(err.message));
        return () => {
            cancelled = true;
        };
    }, [city, hints.length, wantedHints, attempt]);

    const submit = () => {
        const guess = {lat: pin.lat, lng: pin.lng, distance: distanceKm(pin, target)};
        setGame(g => ({...g, guesses: [...g.guesses, guess]}));
        setPin(null);
    };

    const others = useMemo(() => guesses.map((g, i) => ({...g, label: `${i + 1}`})), [guesses]);
    const answer = useMemo(() => over && target ? target : null, [over, target]);

    return (
        <GameLayout
            stats={<>
                <Stat label="Daily" value={game.day.slice(5).split('-').reverse().join('.')}/>
                <Stat label="Guesses" value={`${guesses.length}/${MAX_GUESSES}`}/>
            </>}
            side={error ? (
                <div className="notice"><p>{error}</p><button className="btn primary" onClick={() => setAttempt(n => n + 1)}>Try again</button></div>
            ) : (
                <div className="article">
                    <h1>{!answer ? 'Mystery city' : won ? `Found it: ${city}` : `It was ${city}`}</h1>
                    {answer && <p>{won
                        ? `You found ${city}, ${target.countryName} in ${guesses.length} ${guesses.length === 1 ? 'guess' : 'guesses'}.`
                        : `${city}, ${target.countryName} got away this time.`} A new city appears at midnight UTC.</p>}
                    {!target && <Loading>Loading today’s city…</Loading>}
                    {target && guesses.length === 0 && <p>You know nothing yet. Make a first guess to unlock a hint.</p>}
                    {[...hints].reverse().map(hint => <section className="hint" key={hint.type}><Hint {...hint}/></section>)}
                    {hints.length < wantedHints && (hintError
                        ? <p className="error">{hintError} <button className="link" onClick={() => setAttempt(n => n + 1)}>Retry</button></p>
                        : <p>Unlocking a hint…</p>)}
                    {guesses.length > 0 && (
                        <ol className="guesses" aria-label="Your guesses">
                            {guesses.map((g, i) => <li key={i}><b>{i + 1}</b> {formatDistance(g.distance)}</li>)}
                        </ol>
                    )}
                </div>
            )}
            map={<GuessMap guess={pin} onPick={target && !over ? setPin : undefined} others={others}
                           answer={answer} answerLabel={answer && city}/>}
            actions={over ? <>
                <p>{won ? 'Well done.' : 'Out of guesses.'} Come back tomorrow.</p>
                <div className="buttons">
                    <Link className="btn" to="/play">Quick play</Link>
                    <ShareButton text={resultText(game, won)}/>
                </div>
            </> : <>
                <p>{pin ? 'Click elsewhere to move your pin.'
                    : lastGuess ? <>Your last guess was <strong>{formatDistance(lastGuess.distance)}</strong> off.</>
                        : 'Click the map to place your pin.'}</p>
                <button className="btn primary" onClick={submit} disabled={!pin || !target}>Submit guess</button>
            </>}
        />
    );
}

export default DailyChallenge;
