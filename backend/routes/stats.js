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
        const uRes = await db.query(
            'SELECT UserID AS "UserID", Username AS "Username" FROM Users WHERE LOWER(Username) = LOWER($1)',
            [username]
        );
        const uRow = uRes.rows[0];

        if (!uRow) {
            return res.json({ Username: username, TotalMatches: 0, Wins: 0, Losses: 0, WinRate: 0, TotalRounds: 0, TotalDamageDealt: 0, TotalDamageTaken: 0 });
        }

        const uid = uRow.UserID;
        const mRes = await db.query(
            `SELECT COUNT(*)::int AS "TotalMatches",
                    COALESCE(SUM(CASE WHEN WinnerID = $1 THEN 1 ELSE 0 END), 0)::int AS "Wins",
                    COALESCE(SUM(CASE WHEN WinnerID IS NOT NULL AND WinnerID != $1 THEN 1 ELSE 0 END), 0)::int AS "Losses"
             FROM Matches
             WHERE Player1ID = $1 OR Player2ID = $1`,
            [uid]
        );
        const mRow = mRes.rows[0];

        const rRes = await db.query(
            `SELECT COUNT(*)::int AS "TotalRounds"
             FROM Rounds r
             JOIN Matches m ON r.MatchID = m.MatchID
             WHERE m.Player1ID = $1 OR m.Player2ID = $1`,
            [uid]
        );
        const rRow = rRes.rows[0];

        const dealtRes = await db.query(
            'SELECT COALESCE(SUM(DamageDealt), 0)::int AS "TotalDamageDealt" FROM Moves WHERE PlayerID = $1',
            [uid]
        );
        const dealtRow = dealtRes.rows[0];

        const takenRes = await db.query(
            `SELECT COALESCE(SUM(mv.DamageDealt), 0)::int AS "TotalDamageTaken"
             FROM Moves mv
             JOIN Rounds r ON mv.RoundID = r.RoundID
             JOIN Matches m ON r.MatchID = m.MatchID
             WHERE (m.Player1ID = $1 OR m.Player2ID = $1) AND mv.PlayerID != $1`,
            [uid]
        );
        const takenRow = takenRes.rows[0];

        const favRes = await db.query(
            `SELECT MoveType AS "MoveType", COUNT(*)::int AS "UsageCount"
             FROM Moves
             WHERE PlayerID = $1
             GROUP BY MoveType
             ORDER BY "UsageCount" DESC
             LIMIT 1`,
            [uid]
        );
        const favMoveRow = favRes.rows[0];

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
        const uRes = await db.query(
            'SELECT UserID AS "UserID", Username AS "Username" FROM Users WHERE LOWER(Username) = LOWER($1)',
            [username]
        );
        const uRow = uRes.rows[0];

        if (!uRow) {
            return res.json({ Username: username, TotalMoves: 0, TotalDamageDealt: 0, TotalDamageTaken: 0, Moves: [] });
        }

        const uid = uRow.UserID;
        const dealtRes = await db.query(
            'SELECT COALESCE(SUM(DamageDealt), 0)::int AS "TotalDamageDealt" FROM Moves WHERE PlayerID = $1',
            [uid]
        );
        const dealtRow = dealtRes.rows[0];

        const takenRes = await db.query(
            `SELECT COALESCE(SUM(mv.DamageDealt), 0)::int AS "TotalDamageTaken"
             FROM Moves mv
             JOIN Rounds r ON mv.RoundID = r.RoundID
             JOIN Matches m ON r.MatchID = m.MatchID
             WHERE (m.Player1ID = $1 OR m.Player2ID = $1) AND mv.PlayerID != $1`,
            [uid]
        );
        const takenRow = takenRes.rows[0];

        const { rows: playerMoveRows } = await db.query(
            `SELECT mv.MoveType AS "MoveType",
                    COUNT(*)::int AS "UsageCount",
                    COALESCE(SUM(mv.DamageDealt), 0)::int AS "TotalDamage"
             FROM Moves mv
             WHERE mv.PlayerID = $1
             GROUP BY mv.MoveType
             ORDER BY "UsageCount" DESC`,
            [uid]
        );

        const moves = (playerMoveRows || []).map(r => {
            const usageCount = Number(r.UsageCount) || 0;
            const totalDamage = Number(r.TotalDamage) || 0;
            return {
                MoveType: r.MoveType,
                UsageCount: usageCount,
                TotalDamage: totalDamage,
                AvgDamage: usageCount > 0 ? Number((totalDamage / usageCount).toFixed(1)) : 0
            };
        });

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
            const { rows } = await db.query(
                `SELECT u1.Username AS "Player1",
                        u2.Username AS "Player2",
                        COALESCE(w.Username, 'Draw') AS "Winner",
                        COALESCE(mp.MapName, 'Arena') AS "MapName",
                        m.MatchDate AS "MatchDate"
                 FROM Matches m
                 JOIN Users u1 ON m.Player1ID = u1.UserID
                 JOIN Users u2 ON m.Player2ID = u2.UserID
                 LEFT JOIN Users w ON m.WinnerID = w.UserID
                 LEFT JOIN Maps mp ON m.MapID = mp.MapID
                 WHERE LOWER(u1.Username) = LOWER($1) OR LOWER(u2.Username) = LOWER($1)
                 ORDER BY m.MatchDate DESC, m.MatchID DESC
                 LIMIT 30`,
                [username]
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
        const { rows } = await db.query(
            `SELECT u1.Username AS "Player1",
                    u2.Username AS "Player2",
                    uw.Username AS "Winner",
                    mp.MapName AS "MapName",
                    m.MatchDate AS "MatchDate"
             FROM Matches m
             JOIN Users u1 ON m.Player1ID = u1.UserID
             JOIN Users u2 ON m.Player2ID = u2.UserID
             LEFT JOIN Users uw ON m.WinnerID = uw.UserID
             JOIN Maps mp ON m.MapID = mp.MapID
             ORDER BY m.MatchDate DESC, m.MatchID DESC`
        );
        res.json((rows || []).map(r => ({
            Player1: r.Player1,
            Player2: r.Player2,
            Winner: r.Winner || "Draw",
            MapName: r.MapName || "Arena",
            MatchDate: r.MatchDate || ""
        })));
    } catch (err) {
        console.error("❌ matchHistory error:", err);
        res.status(500).json([]);
    }
});

// 🗺️ MOST PLAYED MAPS (filtered to maps the logged-in user has played when ?username= is given)
router.get("/mostPlayedMap", async (req, res) => {
    const username = (req.query.username || "").trim();

    if (username) {
        try {
            const uRes = await db.query(
                'SELECT UserID AS "UserID" FROM Users WHERE LOWER(Username) = LOWER($1)',
                [username]
            );
            const uRow = uRes.rows[0];
            if (!uRow) return res.json([]);

            const uid = uRow.UserID;
            const { rows } = await db.query(
                `SELECT COALESCE(mp.MapName, 'Arena') AS "MapName",
                        COUNT(*)::int AS "TimesPlayed",
                        COALESCE(SUM(CASE WHEN m.WinnerID = $1 THEN 1 ELSE 0 END), 0)::int AS "Wins"
                 FROM Matches m
                 LEFT JOIN Maps mp ON m.MapID = mp.MapID
                 WHERE m.Player1ID = $1 OR m.Player2ID = $1
                 GROUP BY mp.MapID, mp.MapName
                 ORDER BY "TimesPlayed" DESC, "Wins" DESC`,
                [uid]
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
        const { rows } = await db.query(
            `SELECT mp.MapName AS "MapName", COUNT(*)::int AS "TimesPlayed"
             FROM Matches m
             JOIN Maps mp ON m.MapID = mp.MapID
             GROUP BY mp.MapID, mp.MapName
             ORDER BY "TimesPlayed" DESC`
        );
        res.json((rows || []).map(r => ({
            MapName: r.MapName,
            TimesPlayed: Number(r.TimesPlayed) || 0,
            Wins: 0
        })));
    } catch (err) {
        console.error("❌ mostPlayedMap error:", err);
        res.status(500).json([]);
    }
});

// 👤 INDIVIDUAL PLAYER STATS
router.get("/playerStats/:username", async (req, res) => {
    const username = req.params.username;
    try {
        const { rows } = await db.query(
            `SELECT u.Username AS "Username",
                    COUNT(m.MatchID)::int AS "TotalMatches",
                    SUM(CASE WHEN m.WinnerID = u.UserID THEN 1 ELSE 0 END)::int AS "Wins",
                    SUM(CASE WHEN m.WinnerID IS NOT NULL AND m.WinnerID != u.UserID THEN 1 ELSE 0 END)::int AS "Losses"
             FROM Users u
             LEFT JOIN Matches m ON m.Player1ID = u.UserID OR m.Player2ID = u.UserID
             WHERE u.Username = $1
             GROUP BY u.UserID, u.Username`,
            [username]
        );
        res.json((rows || []).map(r => ({
            Username: r.Username,
            TotalMatches: Number(r.TotalMatches) || 0,
            Wins: Number(r.Wins) || 0,
            Losses: Number(r.Losses) || 0
        })));
    } catch (err) {
        console.error("❌ playerStats error:", err);
        res.status(500).json([]);
    }
});

// 📊 WIN RATE (used by Player Profile)
router.get("/winRate", async (req, res) => {
    try {
        const { rows } = await db.query(
            `SELECT u.Username AS "Username",
                    COUNT(m.MatchID)::int AS "TotalMatches",
                    COALESCE(SUM(CASE WHEN m.WinnerID = u.UserID THEN 1 ELSE 0 END), 0)::int AS "Wins"
             FROM Users u
             LEFT JOIN Matches m ON m.Player1ID = u.UserID OR m.Player2ID = u.UserID
             GROUP BY u.UserID, u.Username`
        );
        res.json((rows || []).map(r => {
            const total = Number(r.TotalMatches) || 0;
            const wins = Number(r.Wins) || 0;
            return {
                Username: r.Username,
                WinRate: total > 0 ? Number(((wins * 100) / total).toFixed(5)) : 0
            };
        }));
    } catch (err) {
        console.error("❌ winRate error:", err);
        res.status(500).json([]);
    }
});

// 🎯 MOST USED MOVE (used by Player Profile)
router.get("/mostUsedMove/:username", async (req, res) => {
    const username = req.params.username;
    try {
        const { rows } = await db.query(
            `SELECT mv.MoveType AS "MoveType", COUNT(*)::int AS "UsageCount"
             FROM Moves mv
             JOIN Users u ON mv.PlayerID = u.UserID
             WHERE u.Username = $1
             GROUP BY mv.MoveType
             ORDER BY "UsageCount" DESC
             LIMIT 1`,
            [username]
        );
        res.json((rows || []).map(r => ({
            MoveType: r.MoveType,
            UsageCount: Number(r.UsageCount) || 0
        })));
    } catch (err) {
        console.error("❌ mostUsedMove error:", err);
        res.status(500).json([]);
    }
});

module.exports = router;
