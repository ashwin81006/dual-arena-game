# 🎮 Duel Arena (Online Multiplayer)

A 2D turn-based fighting game built using **Unity + Node.js + MySQL**, featuring real-time online multiplayer duels across different devices, online knockout tournaments, player statistics, and match history.

## 🚀 Features

- ⚔️ **Online 1v1 Duels**: Play against opponents on different devices using a 4-digit Room Code.
- 🏆 **Online Tournaments (4 / 8 / 16 players)**: Multi-device knockout tournament with live lobby, bracket progression, and champion crowning.
- 🔒 **Simultaneous Secret Move Selection**: Each player picks their 3 moves privately on their own device (no screen-hiding needed!). Once both players lock in, moves are executed simultaneously with synchronized animations and damage resolution.
- 📊 **Player Statistics & Match History**: Persistent stats, win rates, most used moves, and match history stored in MySQL.
- 🗺️ **Multiple Maps**: Castle Arena, Colosseum Arena, Prison Arena, and Cave Arena.
- 🔐 **Account System**: User registration and login for each individual device/player.

## 📦 Setup & Installation

### 1. Database Setup
Ensure MySQL is running, then execute:
```bash
database/database.sql
```

### 2. Backend Server
Configure your database credentials in `backend/.env`:
```env
DB_HOST=localhost
DB_USER=your_user
DB_PASSWORD=your_password
DB_NAME=DuelArenaDB
PORT=3000
```

Start the backend server:
```bash
node backend/server.js
```
The server will output:
- **Local URL**: `http://localhost:3000` (for testing on the host PC)
- **Network URL**: `http://<YOUR_LAN_IP>:3000` (use this on other devices connected to the same WiFi/network)

---

## 🎮 How to Play

### 1. Login / Register
Each player launches the game on their own device and logs into their individual account (or registers a new user).

### 2. Online 1v1 Duels
- **Host Device**:
  1. Click **1v1** from the Main Menu.
  2. Log in with your account.
  3. Click **Create Room**.
  4. Select your map and start the arena. A 4-digit **Room Code** (e.g., `4821`) will be displayed.
- **Guest Device**:
  1. Click **1v1** from the Main Menu and log in.
  2. Enter the host's 4-digit **Room Code** in the input box and click **Join Room**.
  *(If connecting over LAN from another device, you can configure the server address to `http://<HOST_IP>:3000`)*.
- **Battle**:
  1. Both players choose their 3 moves (Light, Heavy, Block) secretly on their own screens.
  2. Once both players submit, the arena reveals both sets of moves and plays the animated combat!
  3. Rounds continue until a player's HP reaches 0.

### 3. Online Tournaments
- **Host Device**:
  1. Click **Tournament** -> **New Tournament**.
  2. Enter Tournament Name and choose player count (4, 8, or 16).
  3. Click **Next** to create the online tournament and enter the **Tournament Lobby**.
  4. Share the Tournament ID with other players.
- **Other Devices**:
  1. Click **Tournament** -> **Load Tournament**.
  2. Select the tournament name / ID from the dropdown to join the lobby.
- **Knockout Bracket**:
  1. When ready, the Host clicks **Start Tournament**.
  2. The bracket is generated on all devices.
  3. When it is your turn to fight, click **Start Match** to enter the duel arena online!
  4. Other players see live match progress on the bracket.
  5. Winners advance automatically until a Grand Champion is crowned!
