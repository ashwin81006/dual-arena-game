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
- **Responsive Canvas Scaling**: All 15 scenes configured with `CanvasScaler` in `ScaleWithScreenSize` (`1920x1080`, Match 0.5) to adapt to all screen shapes (16:9, 19.5:9, 20:9).
- **Dynamic Arena Sizing**: 2D sprite backgrounds automatically center in world space and scale to fill the camera view with zero distortion or black borders.
- **Automatic LAN IP Detection**: Android builds automatically route to the host machine's local Wi-Fi IP.

### 🏆 Online Knockout Tournaments
- Support for **4, 8, or 16-player brackets**.
- Live tournament lobby, real-time bracket updates, and automated match progression.

### 📊 Persistent Player Stats & Accounts
- Startup login & account registration screen (`LoginScreen`).
- Track match history, win rates, favorite moves, and leaderboard standings in MySQL.

---

## 🗺️ Game Scenes Flow

```mermaid
flowchart LR
    A["LoginScreen (Index 0)"] --> B["MainMenu (Index 1)"]
    B --> C["1v1Room (Index 2)"]
    B --> D["TournamentSelect"]
    B --> E["StatsScene"]
    
    C -->|Create Room| F["MapSelection"]
    C -->|Join Room Code| G["DualScene (Battle)"]
    F -->|Host Starts| G
    
    D -->|New / Join| H["TournamentScene (Bracket)"]
    H -->|Start Match| G
```

| Scene Index | Scene Name | Description |
|---|---|---|
| `0` | `LoginScreen` | Startup screen: User authentication and registration. |
| `1` | `MainMenu` | Main navigation hub displaying current logged-in user. |
| `2` | `1v1Room` | 1v1 Online Duel hub: Create room or enter 4-digit code to join. |
| `3` | `DualScene` | The main 2D combat arena with animated battle resolution. |
| `6` | `MapSelection` | Host map picker (Castle, Colosseum, Prison, Cave). |
| `7` | `TournamentSelect` | Choose between creating or joining an online tournament. |
| `5` | `TournamentScene` | Interactive knockout tournament bracket view. |
| `4` | `StatsScene` | Player profiles, win/loss records, and leaderboards. |

---

## 📦 Setup & Installation

### 1. Database Setup
Make sure MySQL is running on your system, then import the database schema:
```bash
mysql -u root -p < database/database.sql
```

### 2. Backend Server Setup
1. Open the project root directory in a terminal.
2. Verify or create `backend/.env`:
   ```env
   DB_HOST=localhost
   DB_USER=root
   DB_PASSWORD=your_mysql_password
   DB_NAME=DuelArenaDB
   PORT=3000
   ```
3. Install dependencies:
   ```bash
   npm install
   ```
4. Start the Node.js backend server:
   ```bash
   node backend/server.js
   ```
   The terminal will output:
   - **Local URL**: `http://localhost:3000` (for testing on the host PC)
   - **Network URL**: `http://<YOUR_WIFI_IP>:3000` (for mobile phones and other devices on LAN)

---

## 📱 Building & Running on Android (Wireless Debugging)

### Prerequisites:
- Ensure your Phone and PC are on the **same Wi-Fi network**.
- Open `Dual-Arena` in Unity Editor.

### Step 1: Pair Android Device via ADB
1. On your Android phone, enable **Developer Options** $\rightarrow$ **Wireless Debugging**.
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
1. In Unity, open **File** $\rightarrow$ **Build Settings** (`Ctrl + Shift + B`).
2. Switch platform to **Android**.
3. In **Run Device**, select your connected wireless device (e.g. `192.168.1.x:xxxx`).
4. Click **Build And Run**. Unity will compile the APK and install it wirelessly onto your phone!

---

## 🎮 How to Play

### 1. Sign In
- Launch the game.
- Enter your **Username** and **Password** (or click **Register Player** to create a new profile).
- Click **Login** to enter the Main Menu.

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
  - Each player chooses 3 moves (0/3): **Light**, **Heavy**, or **Block**.
  - Once both players submit, round animations play out simultaneously.
  - Battle continues round-by-round until one player's HP reaches 0.
  - If any player leaves or disconnects, the remaining player wins by default!

### 3. Online Tournaments
1. **Host**: Select **Tournament** $\rightarrow$ **New Tournament**, choose player count (4, 8, 16), and enter the lobby.
2. **Participants**: Select **Tournament** $\rightarrow$ **Load Tournament**, enter the tournament ID to join the lobby.
3. When everyone is ready, the host starts the tournament and the bracket generates live across all devices!

---

## 🛠️ Troubleshooting

- **UI looks squashed in Unity Editor**:
  - In the Unity **Game** tab, set the aspect ratio dropdown to **16:9** or **1920x1080** instead of "Free Aspect" or "Portrait".
- **Phone cannot reach backend**:
  - Ensure the PC's firewall allows incoming connections on port `3000`.
  - Confirm the phone and PC are connected to the exact same Wi-Fi network.
  - You can verify backend availability in mobile Chrome by browsing to `http://<PC_WIFI_IP>:3000/server-info`.
- **Unity Build "JDK not found"**:
  - In Unity, go to **Edit** $\rightarrow$ **Preferences** $\rightarrow$ **External Tools**.
  - Uncheck and re-check **"JDK Installed with Unity (recommended)"**, or browse to:
    `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK`.

---

## 📜 License
This project is open-source and created for educational and competitive multiplayer gaming.
