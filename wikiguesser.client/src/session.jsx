import React, {createContext, useCallback, useContext, useEffect, useMemo, useState} from 'react';
import createSignalRConnection from './services/signalRService';
import {api} from './services/api';

const SessionContext = createContext(null);
// eslint-disable-next-line react-refresh/only-export-components
export const useSession = () => useContext(SessionContext);

const readStored = () => {
    const token = localStorage.getItem('token');
    const username = localStorage.getItem('username');
    return token && username ? {token, username} : null;
};

export function SessionProvider({children}) {
    const [user, setUser] = useState(readStored);
    const [connection, setConnection] = useState(null);
    // Grows on every (re)connect: the server forgets groups, so pages have to join again
    const [connectedCount, setConnectedCount] = useState(0);
    const [online, setOnline] = useState(false);

    const signIn = useCallback(({token, username}) => {
        localStorage.setItem('token', token);
        localStorage.setItem('username', username);
        setUser({token, username});
    }, []);

    const signOut = useCallback(() => {
        localStorage.removeItem('token');
        localStorage.removeItem('username');
        setUser(null);
    }, []);

    const login = useCallback(async (email, password) =>
        signIn(await api('auth/login', {email, password})), [signIn]);
    const register = useCallback(async (username, email, password) => {
        await api('auth/register', {username, email, password});
        await login(email, password);
    }, [login]);
    const playAsGuest = useCallback(async (username) =>
        signIn(await api('auth/guest', {username})), [signIn]);

    const token = user?.token;
    useEffect(() => {
        if (!token) return;
        let stopped = false;
        let retry;
        const hub = createSignalRConnection('lobbyHub', token);
        const connected = () => {
            if (stopped) return;
            setOnline(true);
            setConnectedCount(count => count + 1);
        };
        hub.onreconnecting(() => setOnline(false));
        hub.onreconnected(connected);

        const start = () => hub.start().then(() => {
            if (stopped) return;
            setConnection(hub);
            connected();
        }).catch(error => {
            if (stopped) return;
            if (error.statusCode === 401 || /401/.test(error.message)) signOut();
            else retry = setTimeout(start, 3000);
        });
        start();

        return () => {
            stopped = true;
            clearTimeout(retry);
            hub.stop();
            setConnection(null);
            setOnline(false);
        };
    }, [token, signOut]);

    const value = useMemo(() => ({
        username: user?.username ?? null, connection, connectedCount, online, login, register, playAsGuest, signOut
    }), [user, connection, connectedCount, online, login, register, playAsGuest, signOut]);

    return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}
