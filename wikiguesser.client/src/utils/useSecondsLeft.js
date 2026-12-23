import {useEffect, useState} from 'react';

// Counts down to a timestamp, so it stays right when the browser slows down a background tab
export default function useSecondsLeft(endsAt) {
    const [, tick] = useState(0);

    useEffect(() => {
        if (!endsAt) return;
        const id = setInterval(() => tick(n => n + 1), 250);
        return () => clearInterval(id);
    }, [endsAt]);

    return endsAt ? Math.max(0, Math.ceil((endsAt - Date.now()) / 1000)) : null;
}
