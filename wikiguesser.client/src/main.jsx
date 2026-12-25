import React from 'react';
import {createRoot} from 'react-dom/client';
import {Analytics} from '@vercel/analytics/react';
import 'leaflet/dist/leaflet.css';
import './index.css';
import App from './App';
import {SessionProvider} from './session';

// Lobby ids are left out of the statistics: they are invite links, and every game would be a separate page
const hideLobbyId = (event) => ({...event, url: event.url.replace(/\/(lobby|game)\/[^/?#]+/, '/$1/id')});

createRoot(document.getElementById('root')).render(
    <SessionProvider>
        <App/>
        <Analytics beforeSend={hideLobbyId}/>
    </SessionProvider>
);
