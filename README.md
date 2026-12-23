# WikiGuesser

WikiGuesser is a multiplayer geo-guessing game where players read Wikipedia articles about cities and try to pinpoint their location on a map.

## Overview

WikiGuesser challenges players to guess the location of cities based on their Wikipedia descriptions with intentionally redacted country names. Players earn points based on how close their guess is to the actual location. The game supports both single-player and multiplayer modes via real-time lobbies.

## Architecture

### Backend (.NET Core API)
- **ASP.NET Core 8.0** - Web API with SignalR for real-time communication
- **EntityFrameworkCore** - ORM for database operations
- **SQL Server** - Database for storing game data, lobbies, and player information
- **SignalR** - For real-time connection
- **External APIs Integration**:
  - Wikipedia API - For retrieving city articles and descriptions
  - GeoNames API - For location data and coordinates
  - WeatherAPI - For retrieving real-time weather information

### Frontend (React)
- **React** - UI library with hooks and context for state management
- **React Router** - For client-side routing
- **SignalR Client** - For real-time connection with the server
- **Leaflet** - Interactive mapping library for placing guesses

### Authentication
- **JWT Authentication** - Token-based authentication for securing API endpoints and SignalR connections

## Key Features

- **Wikipedia Integration**: Dynamically fetches city articles from Wikipedia
- **Location Masking**: Automatically redacts country names to increase difficulty
- **Real-time Multiplayer**: Play with friends in lobby-based game sessions
- **Interactive Map**: Leaflet integration for placing and evaluating guesses
- **Distance Calculation**: Calculates score based on distance from the actual location
- **Dynamic Weather Data**: Shows real-time weather for the location

## API Endpoints

### Authentication
- `POST /api/auth/register` - Register a new user
- `POST /api/auth/login` - Authenticate and receive JWT token
- `POST /api/auth/guest` - Play online under a nickname, without an account

### Lobby Management
- `GET /api/lobby` - Get list of active lobbies
- `GET /api/lobby/{lobbyId}/gamestate` - Get current game state for a lobby

### Wikipedia Data
- `GET /api/wikipedia/randomArticle` - Get an article with its location and weather
- `GET /api/wikipedia/daily` - Get the city of the day
- `GET /api/wikipedia/daily/{city}/hint/{hintLevel}` - Get a daily challenge hint (1-5)
- `GET /api/wikipedia/location/{city}` - Get coordinates for a city

## SignalR (`/lobbyHub`)

### Methods
- `CreateLobby(string lobbyName)`, `JoinLobby(Guid lobbyId)`, `LeaveLobby(Guid lobbyId)`
- `SetReady(Guid lobbyId, bool ready)`
- `StartGame(Guid lobbyId)` - Lobby owner only
- `JoinGame(Guid lobbyId)` - Enter or re-enter a running game, returns its state
- `SubmitGuess(Guid lobbyId, int round, double? latitude, double? longitude)`
- `LeaveGame(Guid lobbyId)`
- `SendLobbyMessage(Guid lobbyId, string message)`

### Events
- `LobbyUpdated` - A lobby was created, changed or closed
- `GameStarted` - The game in a lobby begins
- `GameState` - Full game state, sent on every change
- `ReceiveLobbyMessage` - New chat message

## Game Flow

1. A player creates a lobby and shares its link; guests can join
2. Players mark themselves as ready and the owner starts the game
3. Each round:
   - Players see a Wikipedia article about a city (country name redacted)
   - They have 60 seconds to place their guess on the map
   - The round ends when everyone online has submitted, and the server scores it by distance
4. After 5 rounds, final scores are displayed

## Development Setup

### Prerequisites
- .NET 8.0 SDK
- Node.js (v18+)
- SQL Server
- API keys for GeoNames and WeatherAPI

### Backend Setup
```bash
cd WikiGuesser.Server
dotnet restore
dotnet run
```

### Frontend Setup
```bash
cd wikiguesser.client
npm install
npm run dev
```

## Future Enhancements
- Leaderboards and player statistics
- Customizable game rules (time limits, number of rounds)
- More game modes (countries, landmarks, historical places)
- Mobile responsive design

## License
This project is licensed under the MIT License - see the LICENSE file for details.
