import React, {useEffect, useMemo} from 'react';
import L from 'leaflet';
import {MapContainer, Marker, Polyline, TileLayer, Tooltip, useMap, useMapEvents} from 'react-leaflet';

const pin = (kind) => L.divIcon({
    className: `pin ${kind}`,
    html: '<svg viewBox="0 0 24 32"><path d="M12 1A11 11 0 0 0 1 12c0 8 11 19 11 19s11-11 11-19A11 11 0 0 0 12 1z"/><circle cx="12" cy="12" r="4"/></svg>',
    iconSize: [30, 40],
    iconAnchor: [15, 39],
    tooltipAnchor: [0, -36]
});
const ICONS = {mine: pin('mine'), answer: pin('answer'), other: pin('other')};

function Behaviour({onPick, points}) {
    const map = useMap();
    useMapEvents({click: (e) => onPick?.(e.latlng.wrap())});

    useEffect(() => {
        const observer = new ResizeObserver(() => map.invalidateSize());
        observer.observe(map.getContainer());
        return () => observer.disconnect();
    }, [map]);

    // Show the whole result, or the whole world again when a new round starts
    const key = JSON.stringify(points);
    useEffect(() => {
        const shown = JSON.parse(key);
        if (shown.length) map.fitBounds(shown, {padding: [60, 60], maxZoom: 7});
        else map.setView([25, 10], 2);
    }, [map, key]);

    return null;
}

/*
 * guess: the player's pin; onPick: called with a clicked position, leave out to lock the map
 * answer: shown once known; others: [{lat, lng, label}] drawn next to the player's pin
 */
function GuessMap({guess, onPick, answer, answerLabel, others = []}) {
    const points = useMemo(() => answer
        ? [answer, guess, ...others].filter(Boolean).map(p => [p.lat, p.lng])
        : [], [answer, guess, others]);

    return (
        <MapContainer center={[25, 10]} zoom={2} minZoom={2} worldCopyJump
                      className={onPick ? 'map picking' : 'map'}>
            <TileLayer
                url="https://api.maptiler.com/maps/streets-v2/{z}/{x}/{y}.png?key=Mq3JD1tc90o3DGNaxqEO"
                attribution='&copy; <a href="https://www.maptiler.com/copyright/">MapTiler</a> &copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap contributors</a>'
            />
            <Behaviour onPick={onPick} points={points}/>
            {others.map((other, i) => (
                <React.Fragment key={i}>
                    <Marker position={other} icon={ICONS.other}>
                        <Tooltip permanent direction="top">{other.label}</Tooltip>
                    </Marker>
                    {answer && <Polyline positions={[other, answer]} pathOptions={{color: '#5b6b63', weight: 2, dashArray: '4 6'}}/>}
                </React.Fragment>
            ))}
            {guess && <Marker position={guess} icon={ICONS.mine}/>}
            {guess && answer && <Polyline positions={[guess, answer]} pathOptions={{color: '#c0452b', weight: 3, dashArray: '6 8'}}/>}
            {answer && (
                <Marker position={answer} icon={ICONS.answer}>
                    <Tooltip permanent direction="top">{answerLabel}</Tooltip>
                </Marker>
            )}
        </MapContainer>
    );
}

export default GuessMap;
