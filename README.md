# 🎮 Duel Arena (Online Multiplayer)

A 2D turn-based fighting game built with **Unity (URP) + Node.js (Express) + MySQL**, featuring real-time online multiplayer duels across multiple devices, online knockout tournaments, secret simultaneous move selection, player statistics, and cross-platform mobile support (PC & Android).

---

## 🌟 Key Features

### ⚔️ Online 1v1 Duels
- **4-Digit Room Codes**: Create or join custom rooms with a simple 4-digit code (e.g. `4819`).
- **Dedicated 1v1 Room Hub (`1v1Room`)**: Clean menu with "Create Room", interactive "Join Room" popup dialog, and fast code entry.
- **Host Map Selection**: The host picks the battlefield from 4 unique arenas before sharing the room code.
- **Opponent Readiness Locking**: Host's action buttons remain safely disabled with a live banner until Player 2 connects; round 1 begins seamlessly upon guest arrival.

### 🔒 Secret Simultaneous Move Selection
- **No Screen-Peeking**: Each player picks their 3 moves privately on their own device.
- **Combat Matrix**:
  - **Light Attack**: Fast strike; beats heavy startup.
  - **Heavy Attack**: Crushing blow; pierces shields or deals heavy damage.
  - **Block**: Defends against light strikes.
- **Simultaneous Reveal**: Once both players lock in their moves, the server unlocks them and both devices play animated combat sequences in real time.

### 🛡️ Disconnect & Forfeit Logic (Win By Default)
- **Manual Leave / Forfeit**: If a player exits to the Main Menu or leaves mid-match, the remaining player is immediately declared the winner by default.
- **Heartbeat Timeout (6s)**: If a device crashes, disconnects from Wi-Fi, or closes the app, the backend detects inactivity after 6 seconds, ends the room, and awards victory to the active player.
- **In-Game Result Banner**: Displays `[Player] disconnected! [Winner] wins by default!` with custom result screen status.

### 📱 Mobile & Android Ready
- **Forced Landscape Mode**: Enforced via `ProjectSettings.asset` and runtime code before scene load (`ScreenOrientation.LandscapeLeft`).
- **Responsive Canvas Scaling**: All scenes configured with `CanvasScaler` in `ScaleWithScreenSize` (`1920×1080`, Match 0.5) to adapt to all screen shapes (16:9, 19.5:9, 20:9). Use **Tools → Fix Canvas Scalers (All Scenes)** to reapply from the Unity Editor menu.
- **Dynamic Arena Sizing**: 2D sprite backgrounds automatically center in world space and scale to fill the camera view with zero distortion or black borders.
- **Automatic LAN IP Detection**: Android builds automatically route to the host machine's local Wi-Fi IP.

### 🏆 Online Knockout Tournaments
- Support for **4, 8, or 16-player brackets** (max 16 enforced server-side).
- Live tournament lobby, real-time bracket updates, and automated match progression with winner-by-default on disconnect.

### 🔐 JWT Authentication
- Login returns a **JWT token** (24h expiry, stored in `GameData.currentUserToken`).
- All online room and tournament API endpoints are protected and require `Authorization: Bearer <token>`.
- Stats screens auto-load for the logged-in user — no second login prompt.

### 📊 Persistent Player Stats & Accounts
- Startup login & account registration screen (`LoginScreen`).
- Track match history, win rates, favorite moves, and leaderboard standings in MySQL.

---

## 🗺️ Game Scenes Flow

```
LoginScreen → MainMenu → 1v1Room → MapSelection → DualScene (Battle)
                       → TournamentSelect → TournamentScene (Bracket) → DualScene
                       → StatsScene / PreStat → StatLogin (Player Stats)
```

---

## 📦 Setup & Installation

### 1. Database Setup
Make sure MySQL is running on your system, then import the database schema:
```bash
mysql -u root -p < database/database.sql
```

### 2. Apply Database Migration (first time only)
If upgrading from an older version, run the migration to add new columns:
```bash
# The migration adds: Tournaments.Status/Host/Winner, TournamentMatches.Status/RoomCode
node backend/scratch_migrate.js  # (included in project, delete after running)
```
Alternatively, run these SQL statements manually:
```sql
ALTER TABLE Tournaments ADD COLUMN IF NOT EXISTS Status VARCHAR(20) DEFAULT 'lobby';
ALTER TABLE Tournaments ADD COLUMN IF NOT EXISTS Host VARCHAR(100) DEFAULT '';
ALTER TABLE Tournaments ADD COLUMN IF NOT EXISTS Winner VARCHAR(100) DEFAULT '';
ALTER TABLE TournamentMatches ADD COLUMN IF NOT EXISTS Status VARCHAR(20) DEFAULT 'pending';
ALTER TABLE TournamentMatches ADD COLUMN IF NOT EXISTS RoomCode VARCHAR(20) DEFAULT '';
```

### 3. Backend Server Setup
1. Open the project root directory in a terminal.
2. Verify or create `backend/.env`:
   ```env
   DB_HOST=localhost
   DB_USER=root
   DB_PASSWORD=your_mysql_password
   DB_NAME=DuelArenaDB
   PORT=3000
   JWT_SECRET=your_super_secret_key_here
   ```
3. Install dependencies:
   ```bash
   cd backend
   npm install
   ```
4. Start the Node.js backend server:
   ```bash
   node backend/server.js
   ```
   The terminal will output:
   - **Local URL**: `http://localhost:3000` (for testing on the host PC)
   - **Network URL**: `http://<YOUR_WIFI_IP>:3000` (for mobile phones and other devices on LAN)

### 4. Fix UI for Android (Unity Editor)
After opening the project in Unity, run:
- **Tools → Fix Canvas Scalers (All Scenes)**

This sets all canvases to `Scale With Screen Size (1920×1080, Match 0.5)` and fixes any stretched anchors.

---

## 📱 Building & Running on Android (Wireless Debugging)

### Prerequisites:
- Ensure your Phone and PC are on the **same Wi-Fi network**.
- Open `Dual-Arena` in Unity Editor.

### Step 1: Pair Android Device via ADB
1. On your Android phone, enable **Developer Options** → **Wireless Debugging**.
2. Tap **"Pair device with pairing code"**. Note the **IP:Port** and **6-digit code**.
3. On your PC, open PowerShell and navigate to your Android SDK platform-tools:
   ```powershell
   cd C:\Users\<Username>\AppData\Local\Android\Sdk\platform-tools
   .\adb pair <IP:Port_From_Pairing_Dialog> <6-digit-code>
   ```
4. Once paired, connect using the main wireless debugging IP and Port:
   ```powershell
   .\adb connect <IP:Port_From_Main_Screen>
   .\adb devices
   ```

### Step 2: Build & Run from Unity
1. In Unity, open **File → Build Settings** (`Ctrl + Shift + B`).
2. Switch platform to **Android**.
3. In **Run Device**, select your connected wireless device.
4. Click **Build And Run**. Unity will compile the APK and install it wirelessly onto your phone!

---

## 🎮 How to Play

### 1. Sign In
- Launch the game.
- Enter your **Username** and **Password** (or click **Register Player** to create a new profile).
- Click **Login** to enter the Main Menu. A JWT token is issued and used automatically for all online features.

### 2. 1v1 Online Duel
- **Player 1 (Host)**:
  1. Click **1v1** on the Main Menu.
  2. Click **Create Room**.
  3. Pick a battle map and click **Start**.
  4. You will enter the arena with a room banner showing: `ROOM CODE: [4-digit code] - Waiting for opponent...`.
- **Player 2 (Guest)**:
  1. Click **1v1** on the Main Menu on another device or phone.
  2. Click **Join Room**.
  3. Enter the host's 4-digit code in the popup and click **Join Room** (or press Enter).
  4. Both players enter the match!
- **Combat**:
  - Each player chooses 3 moves: **Light**, **Heavy**, or **Block**.
  - Once both players submit, round animations play out simultaneously.
  - Battle continues round-by-round until one player's HP reaches 0.
  - If any player leaves or disconnects, the remaining player wins by default!

### 3. Online Tournaments
1. **Host**: Select **Tournament → New Tournament**, choose player count (4, 8, or 16 max), enter a name, and proceed to the lobby.
2. **Participants**: Select **Tournament → Join Tournament**, enter the Tournament ID to join the lobby.
3. When everyone is ready, the host starts the tournament. The bracket generates live across all devices!
4. Players fight their assigned matches via the bracket screen. Results advance the bracket automatically.

### 4. Player Stats
- Click **Player Stats** from the main menu.
- If you are already logged in, your stats load instantly — no second login required.

---

## 🛠️ Troubleshooting

- **UI looks squashed in Unity Editor**:
  - In the Unity **Game** tab, set the aspect ratio dropdown to **16:9** or **1920×1080**.
  - Run **Tools → Fix Canvas Scalers (All Scenes)** to fix canvas settings.
- **Phone cannot reach backend**:
  - Ensure the PC's firewall allows incoming connections on port `3000`.
  - Confirm the phone and PC are connected to the exact same Wi-Fi network.
  - Verify backend: open mobile Chrome and browse to `http://<PC_WIFI_IP>:3000/online/server-info`.
- **401 Unauthorized errors in online play**:
  - Make sure you are fully logged in (LoginScreen) before creating or joining rooms.
  - Your JWT token expires after 24 hours — log out and log back in to refresh it.
- **Unity Build "JDK not found"**:
  - In Unity, go to **Edit → Preferences → External Tools**.
  - Uncheck and re-check **"JDK Installed with Unity (recommended)"**.

---

## 📜 License
This project is open-source and created for educational and competitive multiplayer gaming.
