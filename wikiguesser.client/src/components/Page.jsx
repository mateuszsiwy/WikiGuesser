import React, {useState} from 'react';
import {Link} from 'react-router-dom';
import {useSession} from '../session';
import RulesDialog from './RulesDialog';

export function Logo() {
    return <Link to="/" className="logo">Wiki<span>Guesser</span></Link>;
}

// Frame of every page except the game itself
function Page({children, className = ''}) {
    const {username, signOut} = useSession();
    const [showRules, setShowRules] = useState(false);

    return (
        <div className="page">
            <header className="topbar">
                <Logo/>
                <nav>
                    <button className="link" onClick={() => setShowRules(true)}>How to play</button>
                    {username ? (
                        <>
                            <span className="username" title={username}>{username}</span>
                            <button className="link" onClick={signOut}>Log out</button>
                        </>
                    ) : <Link className="link" to="/login">Log in</Link>}
                </nav>
            </header>
            <main className={className}>{children}</main>
            <footer>© 2024 Mateusz Siwy. Articles from Wikipedia, CC BY-SA.</footer>
            {showRules && <RulesDialog onClose={() => setShowRules(false)}/>}
        </div>
    );
}

export default Page;
