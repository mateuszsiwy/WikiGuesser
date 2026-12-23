import React, {useEffect, useRef} from 'react';

function RulesDialog({onClose}) {
    const dialog = useRef(null);
    useEffect(() => dialog.current.showModal(), []);

    return (
        <dialog ref={dialog} className="card rules" onClose={onClose}
                onClick={e => e.target === dialog.current && dialog.current.close()}>
            <div>
                <h2>How to play</h2>
                <h3>Quick play and lobbies</h3>
                <ul>
                    <li>Read the start of a Wikipedia article about a city. The country name is blacked out.</li>
                    <li>Click the map to drop your pin, then submit it within 60 seconds.</li>
                    <li>The closer you are, the more points you get: up to 10,000, and none beyond 2,000 km.</li>
                    <li>A game has 5 rounds. In a lobby everyone gets the same article.</li>
                </ul>
                <h3>Daily challenge</h3>
                <ul>
                    <li>Everyone looks for the same city, new every day.</li>
                    <li>You start with nothing. Each miss unlocks a hint and tells you how far off you were.</li>
                    <li>Land within 50 km in at most 7 guesses.</li>
                </ul>
                <button className="btn primary" onClick={() => dialog.current.close()}>Got it</button>
            </div>
        </dialog>
    );
}

export default RulesDialog;
