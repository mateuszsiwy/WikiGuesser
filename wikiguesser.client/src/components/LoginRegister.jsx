import React, {useEffect, useState} from 'react';
import {useLocation, useNavigate} from 'react-router-dom';
import {useSession} from '../session';
import Loading from './Loading';
import Page from './Page';

function LoginRegister() {
    const {username, login, register} = useSession();
    const navigate = useNavigate();
    const from = useLocation().state?.from ?? '/';
    const [registering, setRegistering] = useState(false);
    const [error, setError] = useState('');
    const [busy, setBusy] = useState(false);

    useEffect(() => {
        if (username) navigate(from, {replace: true});
    }, [username, from, navigate]);

    const submit = async (e) => {
        e.preventDefault();
        const form = new FormData(e.target);
        setBusy(true);
        setError('');
        try {
            if (registering) await register(form.get('username').trim(), form.get('email'), form.get('password'));
            else await login(form.get('email'), form.get('password'));
        } catch (err) {
            setError(err.message);
            setBusy(false);
        }
    };

    return (
        <Page className="centered">
            <form className="card narrow" onSubmit={submit}>
                <h1>{registering ? 'Create an account' : 'Log in'}</h1>
                {registering && (
                    <label>
                        Username
                        <input name="username" autoComplete="username" maxLength={20} required/>
                    </label>
                )}
                <label>
                    E-mail
                    <input name="email" type="email" autoComplete="email" required/>
                </label>
                <label>
                    Password
                    <input name="password" type="password" required
                           autoComplete={registering ? 'new-password' : 'current-password'}/>
                </label>
                {registering && (
                    <p className="aside">At least 6 characters, with a capital letter, a small letter, a digit and a symbol.</p>
                )}
                {error && <p className="error" role="alert">{error}</p>}
                <button className="btn primary" disabled={busy}>{registering ? 'Create account' : 'Log in'}</button>
                {busy && <Loading>One moment…</Loading>}
                <p className="aside">
                    {registering ? 'Already have an account?' : 'New here?'}{' '}
                    <button type="button" className="link" onClick={() => {
                        setRegistering(!registering);
                        setError('');
                    }}>
                        {registering ? 'Log in' : 'Create an account'}
                    </button>
                </p>
            </form>
        </Page>
    );
}

export default LoginRegister;
