import React from 'react';
import {Link} from 'react-router-dom';
import Page from './Page';

function LandingPage() {
    return (
        <Page className="landing">
            <h1>Read the article.<br/>Find the <span className="redacted">country</span>.</h1>
            <p className="lead">
                Every round is a real Wikipedia article about a city, with the country blacked out.
                Drop a pin where you think it is.
            </p>
            <div className="modes">
                <Link to="/daily" className="card mode main-mode">
                    <h2>Daily challenge</h2>
                    <p>One mystery city a day, seven guesses.</p>
                </Link>
                <Link to="/play" className="card mode">
                    <h2>Quick play</h2>
                    <p>Five cities, 60 seconds each. No account needed.</p>
                </Link>
                <Link to="/lobby" className="card mode">
                    <h2>Play with friends</h2>
                    <p>Open a lobby and send the link. Guests welcome.</p>
                </Link>
            </div>
        </Page>
    );
}

export default LandingPage;
