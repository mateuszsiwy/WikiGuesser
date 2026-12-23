import React from 'react';
import {Logo} from './Page';

export function Stat({label, value, urgent}) {
    return <div className={urgent ? 'stat urgent' : 'stat'}><span>{label}</span><strong>{value}</strong></div>;
}

export const formatTime = (seconds) =>
    seconds == null ? '–:––' : `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;

// Text on the left, map on the right, one action bar below
function GameLayout({stats, side, map, actions}) {
    return (
        <div className="game">
            <header className="topbar">
                <Logo/>
                <div className="stats">{stats}</div>
            </header>
            <section className="card side">{side}</section>
            <section className="map-frame">{map}</section>
            <div className="actions" aria-live="polite">{actions}</div>
        </div>
    );
}

export default GameLayout;
