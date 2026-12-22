const express = require("express");
const router = express.Router();
const db = require("../db");

// 📊 PERSONAL OVERALL SUMMARY (strictly for the logged-in user)
router.get("/playerSummary/:username", async (req, res) => {
    const username = (req.params.username || "").trim();
    if (!username) {
        return res.json({ Username: "", TotalMatches: 0, Wins: 0, Losses: 0, WinRate: 0, TotalRounds: 0, TotalDamageDealt: 0, TotalDamageTaken: 0 });
    }

    try {
        const pool = db.promise();
        const [[uRow]] = await pool.query(
            "SELECT UserID, Username FROM Users WHERE LOWER(Username) = LOWER(?)",
            [username]
        );

        if (!uRow) {
            return res.json({ Username: username, TotalMatches: 0, Wins: 0, Losses: 0, WinRate: 0, TotalRounds: 0, TotalDamageDealt: 0, TotalDamageTaken: 0 });
        }

        const uid = uRow.UserID;
        const [[mRow]] = await pool.query(
            `SELECT COUNT(*) AS TotalMatches,
                    COALESCE(SUM(CASE WHEN WinnerID = ? THEN 1 ELSE 0 END), 0) AS Wins,
                    COALESCE(SUM(CASE WHEN WinnerID IS NOT NULL AND WinnerID != ? THEN 1 ELSE 0 END), 0) AS Losses
             FROM Matches
             WHERE Player1ID = ? OR Player2ID = ?`,
            [uid, uid, uid, uid]
        );

        const [[rRow]] = await pool.query(
            `SELECT COUNT(*) AS TotalRounds
             FROM Rounds r
             JOIN Matches m ON r.MatchID = m.MatchID
             WHERE m.Player1ID = ? OR m.Player2ID = ?`,
            [uid, uid]
        );

        const [[dealtRow]] = await pool.query(
            "SELECT COALESCE(SUM(DamageDealt), 0) AS TotalDamageDealt FROM Moves WHERE PlayerID = ?",
            [uid]
        );

        const [[takenRow]] = await pool.query(
            `SELECT COALESCE(SUM(mv.DamageDealt), 0) AS TotalDamageTaken
             FROM Moves mv
             JOIN Rounds r ON mv.RoundID = r.RoundID
             JOIN Matches m ON r.MatchID = m.MatchID
             WHERE (m.Player1ID = ? OR m.Player2ID = ?) AND mv.PlayerID != ?`,
            [uid, uid, uid]
        );

        const [[favMoveRow]] = await pool.query(
            `SELECT MoveType, COUNT(*) AS UsageCount
             FROM Moves
             WHERE PlayerID = ?
             GROUP BY MoveType
             ORDER BY UsageCount DESC
             LIMIT 1`,
            [uid]
        );

        const totalMatches = Number(mRow?.TotalMatches) || 0;
        const wins = Number(mRow?.Wins) || 0;
        const losses = Number(mRow?.Losses) || 0;
        const winRate = totalMatches > 0 ? Number(((wins * 100) / totalMatches).toFixed(1)) : 0;

        res.json({
            Username: uRow.Username,
            TotalMatches: totalMatches,
            Wins: wins,
            Losses: losses,
            WinRate: winRate,
            TotalRounds: Number(rRow?.TotalRounds) || 0,
            TotalDamageDealt: Number(dealtRow?.TotalDamageDealt) || 0,
            TotalDamageTaken: Number(takenRow?.TotalDamageTaken) || 0,
            FavoriteMove: favMoveRow ? favMoveRow.MoveType : "",
            FavoriteMoveCount: favMoveRow ? Number(favMoveRow.UsageCount) || 0 : 0
        });
    } catch (err) {
        console.error("❌ playerSummary error:", err);
        res.status(500).json({ Username: username, TotalMatches: 0, Wins: 0, Losses: 0, WinRate: 0, TotalRounds: 0, TotalDamageDealt: 0, TotalDamageTaken: 0 });
    }
});

// ⚔️ PERSONAL COMBAT BREAKDOWN (strictly for the logged-in user)
async function handleCombatStats(req, res) {
    const username = (req.params.username || req.query.username || "").trim();
    if (!username) {
        return res.json({ Username: "", TotalMoves: 0, TotalDamageDealt: 0, TotalDamageTaken: 0, Moves: [] });
    }

    try {
        const pool = db.promise();
        const [[uRow]] = await pool.query(
            "SELECT UserID, Username FROM Users WHERE LOWER(Username) = LOWER(?)",
            [username]
        );

        if (!uRow) {
            return res.json({ Username: username, TotalMoves: 0, TotalDamageDealt: 0, TotalDamageTaken: 0, Moves: [] });
        }

        const uid = uRow.UserID;
        const [[dealtRow]] = await pool.query(
            "SELECT COALESCE(SUM(DamageDealt), 0) AS TotalDamageDealt FROM Moves WHERE PlayerID = ?",
            [uid]
        );

        const [[takenRow]] = await pool.query(
            `SELECT COALESCE(SUM(mv.DamageDealt), 0) AS TotalDamageTaken
             FROM Moves mv
             JOIN Rounds r ON mv.RoundID = r.RoundID
             JOIN Matches m ON r.MatchID = m.MatchID
             WHERE (m.Player1ID = ? OR m.Player2ID = ?) AND mv.PlayerID != ?`,
            [uid, uid, uid]
        );

        const [playerMoveRows] = await pool.query(
            `SELECT mv.MoveType,
                    COUNT(*) AS UsageCount,
                    COALESCE(SUM(mv.DamageDealt), 0) AS TotalDamage,
                    ROUND(COALESCE(AVG(mv.DamageDealt), 0), 1) AS AvgDamage
             FROM Moves mv
             WHERE mv.PlayerID = ?
             GROUP BY mv.MoveType
             ORDER BY UsageCount DESC`,
            [uid]
        );

        const moves = (playerMoveRows || []).map(r => ({
            MoveType: r.MoveType,
            UsageCount: Number(r.UsageCount) || 0,
            TotalDamage: Number(r.TotalDamage) || 0,
            AvgDamage: Number(r.AvgDamage) || 0
        }));

        const totalMoves = moves.reduce((sum, m) => sum + m.UsageCount, 0);

        res.json({
            Username: uRow.Username,
            TotalMoves: totalMoves,
            TotalDamageDealt: Number(dealtRow?.TotalDamageDealt) || 0,
            TotalDamageTaken: Number(takenRow?.TotalDamageTaken) || 0,
            Moves: moves
        });
    } catch (err) {
        console.error("❌ combatStats error:", err);
        res.status(500).json({ Username: username, TotalMoves: 0, TotalDamageDealt: 0, TotalDamageTaken: 0, Moves: [] });
    }
}

router.get("/combatStats", handleCombatStats);
router.get("/combatStats/:username", handleCombatStats);

// 📜 MATCH HISTORY (filtered by ?username= when provided)
router.get("/matchHistory", async (req, res) => {
    const username = (req.query.username || "").trim();

    if (username) {
        try {
            const [rows] = await db.promise().query(
                `SELECT u1.Username AS Player1,
                        u2.Username AS Player2,
                        COALESCE(w.Username, 'Draw') AS Winner,
                        COALESCE(mp.MapName, 'Arena') AS MapName,
                        m.MatchDate
                 FROM Matches m
                 JOIN Users u1 ON m.Player1ID = u1.UserID
                 JOIN Users u2 ON m.Player2ID = u2.UserID
                 LEFT JOIN Users w ON m.WinnerID = w.UserID
                 LEFT JOIN Maps mp ON m.MapID = mp.MapID
                 WHERE LOWER(u1.Username) = LOWER(?) OR LOWER(u2.Username) = LOWER(?)
                 ORDER BY m.MatchDate DESC, m.MatchID DESC
                 LIMIT 30`,
                [username, username]
            );
            return res.json((rows || []).map(r => ({
                Player1: r.Player1,
                Player2: r.Player2,
                Winner: r.Winner || "Draw",
                MapName: r.MapName || "Arena",
                MatchDate: r.MatchDate || ""
            })));
        } catch (err) {
            console.error("❌ Filtered matchHistory error:", err);
            return res.status(500).json([]);
        }
    }

    try {
        const [result] = await db.promise().query("CALL GetMatchHistory()");
        const rows = (result && result[0] ? result[0] : []).map(r => ({
            Player1: r.Player1,
            Player2: r.Player2,
            Winner: r.Winner || "Draw",
            MapName: r.MapName || "Arena",
            MatchDate: r.MatchDate || ""
        }));
        res.json(rows);
    } catch (err) {
        console.error("❌ GetMatchHistory error:", err);
        res.status(500).json([]);
    }
});

// 🗺️ MOST PLAYED MAPS (filtered to maps the logged-in user has played when ?username= is given)
router.get("/mostPlayedMap", async (req, res) => {
    const username = (req.query.username || "").trim();

    if (username) {
        try {
            const pool = db.promise();
            const [[uRow]] = await pool.query(
                "SELECT UserID FROM Users WHERE LOWER(Username) = LOWER(?)",
                [username]
            );
            if (!uRow) return res.json([]);

            const uid = uRow.UserID;
            const [rows] = await pool.query(
                `SELECT COALESCE(mp.MapName, 'Arena') AS MapName,
                        COUNT(*) AS TimesPlayed,
                        COALESCE(SUM(CASE WHEN m.WinnerID = ? THEN 1 ELSE 0 END), 0) AS Wins
                 FROM Matches m
                 LEFT JOIN Maps mp ON m.MapID = mp.MapID
                 WHERE m.Player1ID = ? OR m.Player2ID = ?
                 GROUP BY mp.MapID, mp.MapName
                 ORDER BY TimesPlayed DESC, Wins DESC`,
                [uid, uid, uid]
            );
            return res.json((rows || []).map(r => ({
                MapName: r.MapName,
                TimesPlayed: Number(r.TimesPlayed) || 0,
                Wins: Number(r.Wins) || 0
            })));
        } catch (err) {
            console.error("❌ User mostPlayedMap error:", err);
            return res.status(500).json([]);
        }
    }

    try {
        const [result] = await db.promise().query("CALL GetMostPlayedMap()");
        const rows = (result && result[0] ? result[0] : []).map(r => ({
            MapName: r.MapName,
            TimesPlayed: Number(r.TimesPlayed) || 0,
            Wins: 0
        }));
        res.json(rows);
    } catch (err) {
        console.error("❌ GetMostPlayedMap error:", err);
        res.status(500).json([]);
    }
});

// 👤 INDIVIDUAL PLAYER STATS
router.get("/playerStats/:username", (req, res) => {
    const username = req.params.username;
    db.query("CALL GetPlayerStats(?)", [username], (err, result) => {
        if (err) {
            console.error("❌ GetPlayerStats error:", err);
            return res.status(500).json([]);
        }
        const rows = (result && result[0] ? result[0] : []).map(r => ({
            Username: r.Username,
            TotalMatches: Number(r.TotalMatches) || 0,
            Wins: Number(r.Wins) || 0,
            Losses: Number(r.Losses) || 0
        }));
        res.json(rows);
    });
});

// 📊 WIN RATE (used by Player Profile)
router.get("/winRate", (req, res) => {
    db.query("CALL GetWinRate()", (err, result) => {
        if (err) {
            console.error("❌ GetWinRate error:", err);
            return res.status(500).json([]);
        }
        const rows = (result && result[0] ? result[0] : []).map(r => ({
            Username: r.Username,
            WinRate: Number(r.WinRate) || 0
        }));
        res.json(rows);
    });
});

// 🎯 MOST USED MOVE (used by Player Profile)
router.get("/mostUsedMove/:username", (req, res) => {
    const username = req.params.username;
    db.query("CALL GetMostUsedMove(?)", [username], (err, result) => {
        if (err) {
            console.error("❌ GetMostUsedMove error:", err);
            return res.status(500).json([]);
        }
        const rows = (result && result[0] ? result[0] : []).map(r => ({
            MoveType: r.MoveType,
            UsageCount: Number(r.UsageCount) || 0
        }));
        res.json(rows);
    });
});

module.exports = router;
