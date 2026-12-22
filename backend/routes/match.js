const express = require("express");
const router = express.Router();
const db = require("../db");
const { verifyToken } = require("../middleware/auth");

// Protect all match write endpoints with JWT auth
router.use(verifyToken);

router.post("/saveMatch", async (req, res) => {
    const { player1, player2, winner, mapId, rounds } = req.body;
    const fixedMapId = (parseInt(mapId, 10) || 0) + 1;

    let parsedRounds;
    try {
        parsedRounds = typeof rounds === "string" ? JSON.parse(rounds || "{\"rounds\":[]}") : (rounds || { rounds: [] });
    } catch (parseErr) {
        return res.status(400).json({ success: false, message: "Invalid rounds JSON" });
    }

    const roundList = Array.isArray(parsedRounds.rounds) ? parsedRounds.rounds : [];
    const getUserQuery = 'SELECT UserID AS "UserID" FROM Users WHERE Username = $1';

    try {
        const p1Res = await db.query(getUserQuery, [player1]);
        if (!p1Res.rows.length) return res.send({ success: false, message: "Player 1 not found" });

        const p2Res = await db.query(getUserQuery, [player2]);
        if (!p2Res.rows.length) return res.send({ success: false, message: "Player 2 not found" });

        const wRes = await db.query(getUserQuery, [winner]);
        if (!wRes.rows.length) return res.send({ success: false, message: "Winner not found" });

        const p1ID = p1Res.rows[0].UserID;
        const p2ID = p2Res.rows[0].UserID;
        const wID = wRes.rows[0].UserID;

        const matchRes = await db.query(
            'INSERT INTO Matches (Player1ID, Player2ID, WinnerID, MapID) VALUES ($1, $2, $3, $4) RETURNING MatchID AS "MatchID"',
            [p1ID, p2ID, wID, fixedMapId]
        );
        const matchId = matchRes.rows[0].MatchID;

        // Update MapStats
        const p1Win = wID === p1ID ? 1 : 0;
        const p2Win = wID === p2ID ? 1 : 0;
        await db.query(
            `INSERT INTO MapStats (MapID, TotalMatchesPlayed, Player1Wins, Player2Wins)
             VALUES ($1, 1, $2, $3)
             ON CONFLICT (MapID) DO UPDATE SET
                 TotalMatchesPlayed = MapStats.TotalMatchesPlayed + 1,
                 Player1Wins = MapStats.Player1Wins + $2,
                 Player2Wins = MapStats.Player2Wins + $3`,
            [fixedMapId, p1Win, p2Win]
        );

        // Update PlayerStats once per unique participant
        const uniquePlayerIds = p1ID === p2ID ? [p1ID] : [p1ID, p2ID];
        for (const uid of uniquePlayerIds) {
            const won = uid === wID ? 1 : 0;
            const lost = uid !== wID ? 1 : 0;
            await db.query(
                `INSERT INTO PlayerStats (UserID, TotalMatches, Wins, Losses)
                 VALUES ($1, 1, $2, $3)
                 ON CONFLICT (UserID) DO UPDATE SET
                     TotalMatches = PlayerStats.TotalMatches + 1,
                     Wins = PlayerStats.Wins + $2,
                     Losses = PlayerStats.Losses + $3`,
                [uid, won, lost]
            );
        }

        // Insert Rounds + Moves
        const userIdCache = new Map([[player1, p1ID], [player2, p2ID], [winner, wID]]);
        for (const round of roundList) {
            const roundRes = await db.query(
                'INSERT INTO Rounds (MatchID, RoundNumber) VALUES ($1, $2) RETURNING RoundID AS "RoundID"',
                [matchId, round.roundNumber]
            );
            const roundId = roundRes.rows[0].RoundID;
            const moveList = Array.isArray(round.moves) ? round.moves : [];

            for (const move of moveList) {
                let playerID = userIdCache.get(move.player);
                if (!playerID) {
                    const uRes = await db.query(getUserQuery, [move.player]);
                    if (!uRes.rows.length) continue;
                    playerID = uRes.rows[0].UserID;
                    userIdCache.set(move.player, playerID);
                }

                const dmg = Number(move.damage) || 0;
                await db.query(
                    "INSERT INTO Moves (RoundID, PlayerID, MoveType, DamageDealt) VALUES ($1, $2, $3, $4)",
                    [roundId, playerID, move.move, dmg]
                );

                await db.query(
                    "UPDATE PlayerStats SET TotalDamageDealt = TotalDamageDealt + $1 WHERE UserID = $2",
                    [dmg, playerID]
                );

                const opponentID = playerID === p1ID ? p2ID : p1ID;
                await db.query(
                    "UPDATE PlayerStats SET TotalDamageTaken = TotalDamageTaken + $1 WHERE UserID = $2",
                    [dmg, opponentID]
                );
            }
        }

        res.send({ success: true, matchId });
    } catch (err) {
        console.error("SAVE MATCH ERROR:", err);
        res.send({ success: false });
    }
});

module.exports = router;
