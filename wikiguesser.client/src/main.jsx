import React from 'react';
import {createRoot} from 'react-dom/client';
import 'leaflet/dist/leaflet.css';
import './index.css';
import App from './App';
import {SessionProvider} from './session';

createRoot(document.getElementById('root')).render(
    <SessionProvider>
        <App/>
    </SessionProvider>
);
