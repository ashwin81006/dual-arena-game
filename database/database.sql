-- PostgreSQL schema & seed data for Duel Arena (compatible with Neon & local PostgreSQL)
-- Run in Neon SQL Editor or via: psql "$DATABASE_URL" -f database/database.sql

CREATE TABLE IF NOT EXISTS Users (
    UserID SERIAL PRIMARY KEY,
    Username VARCHAR(50) NOT NULL UNIQUE,
    Password VARCHAR(255) NOT NULL,
    CreatedAt TIMESTAMPTZ DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS Maps (
    MapID SERIAL PRIMARY KEY,
    MapName VARCHAR(50) NOT NULL
);

CREATE TABLE IF NOT EXISTS Matches (
    MatchID SERIAL PRIMARY KEY,
    Player1ID INT NOT NULL REFERENCES Users(UserID),
    Player2ID INT NOT NULL REFERENCES Users(UserID),
    WinnerID INT NULL REFERENCES Users(UserID),
    MapID INT NOT NULL REFERENCES Maps(MapID),
    MatchDate TIMESTAMPTZ DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS Rounds (
    RoundID SERIAL PRIMARY KEY,
    MatchID INT NOT NULL REFERENCES Matches(MatchID),
    RoundNumber INT NOT NULL
);

CREATE TABLE IF NOT EXISTS Moves (
    MoveID SERIAL PRIMARY KEY,
    RoundID INT NOT NULL REFERENCES Rounds(RoundID),
    PlayerID INT NOT NULL REFERENCES Users(UserID),
    MoveType VARCHAR(20) NOT NULL,
    DamageDealt INT DEFAULT 0
);

CREATE TABLE IF NOT EXISTS PlayerStats (
    StatID SERIAL PRIMARY KEY,
    UserID INT NOT NULL UNIQUE REFERENCES Users(UserID),
    TotalMatches INT DEFAULT 0,
    Wins INT DEFAULT 0,
    Losses INT DEFAULT 0,
    TotalDamageDealt INT DEFAULT 0,
    TotalDamageTaken INT DEFAULT 0
);

CREATE TABLE IF NOT EXISTS MapStats (
    MapStatID SERIAL PRIMARY KEY,
    MapID INT NOT NULL UNIQUE REFERENCES Maps(MapID),
    TotalMatchesPlayed INT DEFAULT 0,
    Player1Wins INT DEFAULT 0,
    Player2Wins INT DEFAULT 0
);

CREATE TABLE IF NOT EXISTS Rules (
    RuleType VARCHAR(50) PRIMARY KEY,
    Title TEXT,
    LeftText TEXT,
    RightText TEXT
);

CREATE TABLE IF NOT EXISTS Rooms (
    RoomCode VARCHAR(10) PRIMARY KEY,
    Host VARCHAR(50) NOT NULL,
    Guest VARCHAR(50) NULL,
    MapID INT NOT NULL DEFAULT 0,
    Status VARCHAR(30) NOT NULL DEFAULT 'waiting',
    CurrentRound INT NOT NULL DEFAULT 1,
    P1Moves JSONB NULL,
    P2Moves JSONB NULL,
    P1HP INT NOT NULL DEFAULT 100,
    P2HP INT NOT NULL DEFAULT 100,
    Winner VARCHAR(50) NULL,
    DisconnectedUser VARCHAR(50) NULL,
    CreatedAt TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    HostLastSeen TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    GuestLastSeen TIMESTAMPTZ NULL
);

-- Seed maps, map stats, and 1v1 rules idempotently
INSERT INTO Maps (MapID, MapName) VALUES
(1, 'Castle Arena'),
(2, 'Colosseum Arena'),
(3, 'Prison Arena'),
(4, 'Cave Arena')
ON CONFLICT (MapID) DO NOTHING;

SELECT setval(pg_get_serial_sequence('maps', 'mapid'), COALESCE((SELECT MAX(MapID) FROM Maps), 1));

INSERT INTO MapStats (MapStatID, MapID) VALUES
(1, 1),
(2, 2),
(3, 3),
(4, 4)
ON CONFLICT (MapID) DO NOTHING;

SELECT setval(pg_get_serial_sequence('mapstats', 'mapstatid'), COALESCE((SELECT MAX(MapStatID) FROM MapStats), 1));

INSERT INTO Rules (RuleType, Title, LeftText, RightText) VALUES
(
'1v1',
'Rules (1v1 Battle)',
'GAME FLOW:
- Two players fight online from different devices
- Each player selects 3 moves on their own device
- Moves execute automatically once both players submit
- Reduce opponent HP to 0 to win

MOVES:
- Light Attack: Fast low damage
- Heavy Attack: Slow high damage
- Block: Defensive move',
'MOVE RESULTS:

- Light vs Heavy:
Heavy beats Light

- Heavy vs Block:
Block reflects damage

- Light vs Block:
Light breaks block

- Same move:
No HP loss'
)
ON CONFLICT (RuleType) DO NOTHING;
