import React, {useState} from 'react';
import {Link, useLocation} from 'react-router-dom';
import {useSession} from '../session';
import Loading from './Loading';

function GuestForm() {
    const {playAsGuest} = useSession();
    const {pathname} = useLocation();
    const [nickname, setNickname] = useState('');
    const [error, setError] = useState('');
    const [busy, setBusy] = useState(false);

    const submit = async (e) => {
        e.preventDefault();
        setBusy(true);
        setError('');
        try {
            await playAsGuest(nickname);
        } catch (err) {
            setError(err.message);
            setBusy(false);
        }
    };

    return (
        <form className="card narrow" onSubmit={submit}>
            <h1>Pick a nickname</h1>
            <p>Other players will see it. You do not need an account.</p>
            <label>
                Nickname
                <input value={nickname} onChange={e => setNickname(e.target.value)} maxLength={20}
                       placeholder="Leave empty for a random one" autoFocus/>
            </label>
            {error && <p className="error" role="alert">{error}</p>}
            <button className="btn primary" disabled={busy}>Play as guest</button>
            {busy && <Loading>Joining…</Loading>}
            <p className="aside">Have an account? <Link to="/login" state={{from: pathname}}>Log in</Link></p>
        </form>
    );
}

export default GuestForm;
