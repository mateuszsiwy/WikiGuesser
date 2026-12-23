import React from 'react';
import {BrowserRouter as Router, Navigate, Route, Routes} from 'react-router-dom';
import LandingPage from './components/LandingPage';
import LoginRegister from './components/LoginRegister';
import SoloGame from './components/SoloGame';
import OnlineGame from './components/OnlineGame';
import DailyChallenge from './components/DailyChallenge';
import LobbyList from './components/LobbyList';
import LobbyRoom from './components/LobbyRoom';
import ChatComponent from './components/ChatComponent';

function App() {
    return (
        <Router>
            <Routes>
                <Route path="/" element={<LandingPage/>}/>
                <Route path="/play" element={<SoloGame/>}/>
                <Route path="/daily" element={<DailyChallenge/>}/>
                <Route path="/lobby" element={<LobbyList/>}/>
                <Route path="/lobby/:lobbyId" element={<LobbyRoom/>}/>
                <Route path="/game/:lobbyId" element={<OnlineGame/>}/>
                <Route path="/login" element={<LoginRegister/>}/>
                <Route path="/chat" element={<ChatComponent/>}/>
                <Route path="/gamemodes/game" element={<Navigate to="/play" replace/>}/>
                <Route path="*" element={<Navigate to="/" replace/>}/>
            </Routes>
        </Router>
    );
}

export default App;
