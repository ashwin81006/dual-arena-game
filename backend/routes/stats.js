const express = require("express");
const router = express.Router();
const db = require("../db");

// 🥇 TOP PLAYERS
router.get("/topPlayers", (req, res) => {
    db.query("CALL GetTopPlayers()", (err, result) => {
        if (err) {
            console.error("❌ GetTopPlayers error:", err);
            return res.status(500).json([]);
        }
        const rows = (result && result[0] ? result[0] : []).map(r => ({
            Username: r.Username,
            Wins: Number(r.Wins) || 0
        }));
        res.json(rows);
    });
});

// 📜 MATCH HISTORY
router.get("/matchHistory", (req, res) => {
    db.query("CALL GetMatchHistory()", (err, result) => {
        if (err) {
            console.error("❌ GetMatchHistory error:", err);
            return res.status(500).json([]);
        }
        const rows = (result && result[0] ? result[0] : []).map(r => ({
            Player1: r.Player1,
            Player2: r.Player2,
            Winner: r.Winner || "Draw",
            MapName: r.MapName || "Arena",
            MatchDate: r.MatchDate || ""
        }));
        res.json(rows);
    });
});

// 🗺️ MOST PLAYED MAP
router.get("/mostPlayedMap", (req, res) => {
    db.query("CALL GetMostPlayedMap()", (err, result) => {
        if (err) {
            console.error("❌ GetMostPlayedMap error:", err);
            return res.status(500).json([]);
        }
        const rows = (result && result[0] ? result[0] : []).map(r => ({
            MapName: r.MapName,
            TimesPlayed: Number(r.TimesPlayed) || 0
        }));
        res.json(rows);
    });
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

// 📊 WIN RATE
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

// 🎯 MOST USED MOVE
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
