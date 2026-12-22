-- For managed cloud MySQL (e.g., Aiven defaultdb), select your target database before running
-- and skip/adjust CREATE DATABASE / USE as needed.
CREATE DATABASE IF NOT EXISTS DuelArenaDB;
USE DuelArenaDB;

CREATE TABLE IF NOT EXISTS Users (
    UserID INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(50) NOT NULL UNIQUE,
    Password VARCHAR(255) NOT NULL,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS Maps (
    MapID INT AUTO_INCREMENT PRIMARY KEY,
    MapName VARCHAR(50) NOT NULL
);

CREATE TABLE IF NOT EXISTS Matches (
    MatchID INT AUTO_INCREMENT PRIMARY KEY,
    Player1ID INT NOT NULL,
    Player2ID INT NOT NULL,
    WinnerID INT NULL,
    MapID INT NOT NULL,
    MatchDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    FOREIGN KEY (Player1ID) REFERENCES Users(UserID),
    FOREIGN KEY (Player2ID) REFERENCES Users(UserID),
    FOREIGN KEY (WinnerID) REFERENCES Users(UserID),
    FOREIGN KEY (MapID) REFERENCES Maps(MapID)
);

CREATE TABLE IF NOT EXISTS Rounds (
    RoundID INT AUTO_INCREMENT PRIMARY KEY,
    MatchID INT NOT NULL,
    RoundNumber INT NOT NULL,

    FOREIGN KEY (MatchID) REFERENCES Matches(MatchID)
);

CREATE TABLE IF NOT EXISTS Moves (
    MoveID INT AUTO_INCREMENT PRIMARY KEY,
    RoundID INT NOT NULL,
    PlayerID INT NOT NULL,
    MoveType VARCHAR(20) NOT NULL,
    DamageDealt INT DEFAULT 0,

    FOREIGN KEY (RoundID) REFERENCES Rounds(RoundID),
    FOREIGN KEY (PlayerID) REFERENCES Users(UserID)
);

CREATE TABLE IF NOT EXISTS PlayerStats (
    StatID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL UNIQUE,
    TotalMatches INT DEFAULT 0,
    Wins INT DEFAULT 0,
    Losses INT DEFAULT 0,
    TotalDamageDealt INT DEFAULT 0,
    TotalDamageTaken INT DEFAULT 0,

    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);

CREATE TABLE IF NOT EXISTS MapStats (
    MapStatID INT AUTO_INCREMENT PRIMARY KEY,
    MapID INT NOT NULL UNIQUE,
    TotalMatchesPlayed INT DEFAULT 0,
    Player1Wins INT DEFAULT 0,
    Player2Wins INT DEFAULT 0,

    FOREIGN KEY (MapID) REFERENCES Maps(MapID)
);

CREATE TABLE IF NOT EXISTS Rules (
    RuleType VARCHAR(50) PRIMARY KEY,
    Title TEXT,
    LeftText TEXT,
    RightText TEXT
);

-- Seed maps, map stats, and 1v1 rules idempotently
INSERT IGNORE INTO Maps (MapID, MapName) VALUES
(1, 'Castle Arena'),
(2, 'Colosseum Arena'),
(3, 'Prison Arena'),
(4, 'Cave Arena');

INSERT IGNORE INTO MapStats (MapStatID, MapID) VALUES
(1, 1),
(2, 2),
(3, 3),
(4, 4);

INSERT IGNORE INTO Rules (RuleType, Title, LeftText, RightText) VALUES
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
);

-- Stored procedures used by backend routes
DROP PROCEDURE IF EXISTS GetTopPlayers;
DROP PROCEDURE IF EXISTS GetTournamentStats;
DROP PROCEDURE IF EXISTS GetMatchHistory;
DROP PROCEDURE IF EXISTS GetMostPlayedMap;
DROP PROCEDURE IF EXISTS GetWinRate;
DROP PROCEDURE IF EXISTS GetPlayerStats;
DROP PROCEDURE IF EXISTS GetMostUsedMove;
DROP PROCEDURE IF EXISTS GetRules;

DELIMITER //

CREATE PROCEDURE GetMatchHistory()
BEGIN
    SELECT
        u1.Username AS Player1,
        u2.Username AS Player2,
        uw.Username AS Winner,
        mp.MapName,
        m.MatchDate
    FROM Matches m
    JOIN Users u1 ON m.Player1ID = u1.UserID
    JOIN Users u2 ON m.Player2ID = u2.UserID
    LEFT JOIN Users uw ON m.WinnerID = uw.UserID
    JOIN Maps mp ON m.MapID = mp.MapID
    ORDER BY m.MatchDate DESC, m.MatchID DESC;
END //

CREATE PROCEDURE GetMostPlayedMap()
BEGIN
    SELECT mp.MapName, COUNT(*) AS TimesPlayed
    FROM Matches m
    JOIN Maps mp ON m.MapID = mp.MapID
    GROUP BY mp.MapID, mp.MapName
    ORDER BY TimesPlayed DESC;
END //

CREATE PROCEDURE GetWinRate()
BEGIN
    SELECT
        u.Username,
        IFNULL(
            (
                SELECT COUNT(*)
                FROM Matches m
                WHERE m.WinnerID = u.UserID
            ) * 100.0
            /
            NULLIF(
                (
                    SELECT COUNT(*)
                    FROM Matches m
                    WHERE m.Player1ID = u.UserID OR m.Player2ID = u.UserID
                ), 0
            ),
        0) AS WinRate
    FROM Users u;
END //

CREATE PROCEDURE GetPlayerStats(IN uname VARCHAR(50))
BEGIN
    SELECT
        u.Username,
        COUNT(m.MatchID) AS TotalMatches,
        SUM(CASE WHEN m.WinnerID = u.UserID THEN 1 ELSE 0 END) AS Wins,
        SUM(CASE WHEN m.WinnerID IS NOT NULL AND m.WinnerID != u.UserID THEN 1 ELSE 0 END) AS Losses
    FROM Users u
    LEFT JOIN Matches m
        ON m.Player1ID = u.UserID OR m.Player2ID = u.UserID
    WHERE u.Username = uname
    GROUP BY u.UserID, u.Username;
END //

CREATE PROCEDURE GetMostUsedMove(IN uname VARCHAR(50))
BEGIN
    SELECT mv.MoveType, COUNT(*) AS UsageCount
    FROM Moves mv
    JOIN Users u ON mv.PlayerID = u.UserID
    WHERE u.Username = uname
    GROUP BY mv.MoveType
    ORDER BY UsageCount DESC
    LIMIT 1;
END //

CREATE PROCEDURE GetRules()
BEGIN
    SELECT * FROM Rules WHERE RuleType = '1v1' LIMIT 1;
END //

DELIMITER ;
