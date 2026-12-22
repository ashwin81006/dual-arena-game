# Duel Arena (Online 1v1 Multiplayer)

A 2D turn-based arena fighting game built with **Unity 6 (URP)**, **Node.js (Express 5)**, and **PostgreSQL (Neon-ready)**, featuring real-time online 1v1 duels across **PC** and **Android**, secret simultaneous move selection, disconnect/forfeit handling, Swagger API documentation, and player-scoped match analytics.

---

## Key Features

### Online 1v1 Duels
- **4-Digit Room Codes**: Hosts select an arena in `MapSelection` to generate a unique 4-digit room code; guests enter the code from `1v1Room` to join.
- **Same-Account Guard**: The server blocks a player from joining their own room with the same username.
- **4 Battle Arenas**: Castle Arena, Colosseum Arena, Prison Arena, and Cave Arena (`bg0`–`bg3`).
- **Simultaneous Combat Resolution**: Both players secretly lock in 3 moves (**Light Attack**, **Heavy Attack**, **Block**) per round before animations and damage resolve simultaneously:
  - **Light Attack** beats **Block**
  - **Heavy Attack** beats **Light Attack**
  - **Block** deflects **Heavy Attack** (reflect damage)
  - Matching moves result in a **Draw** (0 damage)

### Quit, Disconnect & Background Support
- **In-Game Quit Confirmation**: Players can forfeit mid-match via the top **Quit** button (or `Esc`); the opponent automatically wins and the match is saved once.
- **Game Over Navigation**: Displays **YOU WIN!** / **YOU LOSE**, final HP totals, and returns cleanly to **Main Menu** or **1v1 Menu**.
- **PC & Mobile Background Handling**: `Application.runInBackground` keeps PC rounds and room polling alive during Alt-Tab, while a 60-second heartbeat window + immediate `OnApplicationPause`/`OnApplicationFocus` resync prevents false forfeits during brief mobile app switches.

### Authentication & Security
- Passwords hashed with **bcryptjs** (automatic upgrade for legacy plaintext rows on login).
- **24-hour JWT authentication** protecting `/online/*` and `/match/*` endpoints (`Authorization: Bearer <token>`).
- Swagger UI API docs at `/api-docs` (automatically gated off in `NODE_ENV=production` unless `ENABLE_SWAGGER=true`).

### User-Scoped Game Analytics
From **Main Menu → Stats** (`StatsScene`), the logged-in user can view their personal stats:
- **Player Profile**: Matches played, wins, losses, win rate, rounds fought, favorite move, damage dealt/taken, and rank tier.
- **Match History**: Personal win/loss history with opponent names and arenas.
- **Most Played Map**: Only the arenas the logged-in user has played, with match and win counts.
- **Combat Stats**: Damage dealt/taken and per-move (`Light`, `Heavy`, `Block`) usage count, share %, total damage, and average damage.

---

## Scene Flow

```
LoginScreen → MainMenu → 1v1Room → MapSelection → DualScene (Battle)
                       → StatsScene (Player Profile / Match History / Most Played Map / Combat Stats)
                       → HowToPlay overlay (rules fetched from GET /rules/1v1)
```

---

## Project Structure

```
dual-arena-game/
├── Dual-Arena/                 # Unity 6 (6000.3.8f1) URP 2D project
│   ├── Assets/
│   │   ├── Animation/          # Knight & Orc combat/idle/hit/death animations
│   │   ├── Art/                # Arena backgrounds, sprites, and AppIcon
│   │   ├── Editor/             # SceneScalerUtility (Tools menu)
│   │   ├── Scenes/             # LoginScreen, MainMenu, 1v1Room, MapSelection, DualScene, StatsScene, etc.
│   │   └── Scripts/            # APIManager, RoundManager, MoveSelectionManager, StatsUIManager, etc.
│   └── ProjectSettings/        # Unified icons, splash screen, 1920x1080 landscape, Input System
├── backend/                    # Node.js + Express 5 REST API
│   ├── middleware/auth.js      # JWT Bearer verification
│   ├── routes/
│   │   ├── auth.js             # /auth/register, /auth/login, /auth/users
│   │   ├── match.js            # /match/saveMatch (protected)
│   │   ├── online.js           # /online/server-info, /online/room/* (protected)
│   │   ├── rules.js            # /rules/:type, /rules/rules
│   │   └── stats.js            # /stats/playerSummary/:u, /stats/combatStats/:u, /stats/matchHistory, /stats/mostPlayedMap
│   ├── config.js               # Environment / JWT secret validation
│   ├── db.js                   # PostgreSQL connection pool (Neon & local PG)
│   ├── server.js               # Express app entry point + /health + /api-docs
│   └── swagger.js              # OpenAPI 3.0.3 specification
└── database/
    └── database.sql            # PostgreSQL schema & seed data
```

---

## Setup & Running Locally

### 1. Database Setup (Neon or Local PostgreSQL)
Run [database/database.sql](database/database.sql) in the **Neon SQL Editor**, or via `psql`:
```bash
psql "$DATABASE_URL" -f database/database.sql
```

### 2. Backend Configuration & Start
Create `backend/.env` (see `backend/.env.example`):
```env
PORT=3000
NODE_ENV=development
ENABLE_SWAGGER=true
JWT_SECRET=replace-with-a-strong-random-secret
DATABASE_URL=postgresql://user:password@ep-example.region.aws.neon.tech/neondb?sslmode=require
```
For local PostgreSQL instead of `DATABASE_URL`, set `DB_HOST`, `DB_PORT=5432`, `DB_USER`, `DB_PASSWORD`, `DB_NAME=DuelArenaDB`, and `DB_SSL=false`.

Install dependencies and run the backend:
```bash
cd backend
npm install
npm start
```
The server prints both `http://localhost:3000` (PC) and your LAN IPv4 URL (`http://<YOUR_WIFI_IP>:3000`) for mobile testing, with interactive Swagger docs at `http://localhost:3000/api-docs` and healthcheck at `http://localhost:3000/health`.

### 3. Unity Client (PC & Android)
- Open `Dual-Arena` in **Unity 6 (6000.3.8f1)**.
- Check `Dual-Arena/Assets/Scripts/GameData.cs`:
  - `DefaultLocalUrl` (`http://localhost:3000`) is used on PC Editor/Standalone.
  - `DefaultLanUrl` (`http://<YOUR_WIFI_IP>:3000`) is used in Android development builds on the same Wi-Fi.
  - Set `ProductionServerURL` to your deployed HTTPS backend URL before exporting public release builds.
- To verify C# scripts from CLI:
  ```bash
  dotnet build Dual-Arena/Assembly-CSharp.csproj
  ```
- **Build & Run (PC or Android APK)**: Open **File → Build Settings**, choose **Windows** or **Android**, and click **Build** / **Build And Run**.
