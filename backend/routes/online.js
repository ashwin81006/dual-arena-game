const express = require("express");
const router = express.Router();
const os = require("os");
const db = require("../db");

// In-memory state for active rooms and tournaments
const rooms = new Map();
const tournaments = new Map();

// Helper to get local network IPv4 addresses
function getLocalIPs() {
    const nets = os.networkInterfaces();
    const ips = [];
    for (const name of Object.keys(nets)) {
        for (const net of nets[name]) {
            if (net.family === "IPv4" && !net.internal) {
                ips.push(net.address);
            }
        }
    }
    return ips;
}

// ---------------------------------------------------------------------
// SERVER INFO
// ---------------------------------------------------------------------
router.get("/server-info", (req, res) => {
    res.json({
        status: "online",
        ips: getLocalIPs(),
        port: 3000,
        activeRooms: rooms.size,
        activeTournaments: tournaments.size
    });
});

// ---------------------------------------------------------------------
// 1V1 DUEL ROOMS
// ---------------------------------------------------------------------

// Helper: Generate unique 4-digit room code
function generateRoomCode() {
    let code;
    do {
        code = Math.floor(1000 + Math.random() * 9000).toString();
    } while (rooms.has(code));
    return code;
}

// CREATE ROOM
router.post("/room/create", (req, res) => {
    const { host, mapId } = req.body;
    if (!host) {
        return res.json({ success: false, message: "Host username required" });
    }

    const roomCode = generateRoomCode();
    const room = {
        roomCode,
        host,
        guest: null,
        mapId: parseInt(mapId) || 0,
        status: "waiting", // "waiting", "ready", "playing", "round_complete", "finished"
        currentRound: 1,
        p1Moves: null,
        p2Moves: null,
        p1HP: 100,
        p2HP: 100,
        winner: null,
        rematchHost: false,
        rematchGuest: false,
        createdAt: Date.now(),
        hostLastSeen: Date.now(),
        guestLastSeen: null
    };

    rooms.set(roomCode, room);
    console.log(`[ONLINE] Room ${roomCode} created by ${host}`);

    res.json({ success: true, roomCode, room });
});

// JOIN ROOM
router.post("/room/join", (req, res) => {
    const { guest, roomCode } = req.body;
    if (!guest || !roomCode) {
        return res.json({ success: false, message: "Guest username and roomCode required" });
    }

    const room = rooms.get(roomCode.toString().trim());
    if (!room) {
        return res.json({ success: false, message: "Room not found" });
    }

    if (room.status !== "waiting") {
        return res.json({ success: false, message: "Room is already in progress or full" });
    }

    room.guest = guest;
    room.status = "ready";
    room.guestLastSeen = Date.now();
    console.log(`[ONLINE] ${guest} joined Room ${roomCode} with host ${room.host}`);

    res.json({ success: true, room });
});

// LIST OPEN ROOMS
router.get("/room/list", (req, res) => {
    const list = [];
    for (const room of rooms.values()) {
        if (room.status === "waiting") {
            list.push({
                roomCode: room.roomCode,
                host: room.host,
                mapId: room.mapId,
                createdAt: room.createdAt
            });
        }
    }
    res.json(list);
});

// GET ROOM STATUS
router.get("/room/status/:roomCode", (req, res) => {
    const roomCode = req.params.roomCode.toString().trim();
    const room = rooms.get(roomCode);
    if (!room) {
        return res.json({ success: false, message: "Room not found" });
    }

    const { user } = req.query;
    const now = Date.now();
    if (user) {
        const u = user.toString().trim().toLowerCase();
        if (room.host && u === room.host.toLowerCase()) room.hostLastSeen = now;
        if (room.guest && u === room.guest.toLowerCase()) room.guestLastSeen = now;
    }

    // Heartbeat timeout detection: if one user stopped polling for >6s during an active 2-player game
    if (room.guest && room.status !== "finished") {
        const TIMEOUT_MS = 6000;
        if (room.hostLastSeen && (now - room.hostLastSeen > TIMEOUT_MS)) {
            room.status = "finished";
            room.winner = room.guest;
            room.disconnectedUser = room.host;
            console.log(`[ONLINE] Host ${room.host} timed out (>6s) in Room ${roomCode}. ${room.guest} wins by default!`);
        } else if (room.guestLastSeen && (now - room.guestLastSeen > TIMEOUT_MS)) {
            room.status = "finished";
            room.winner = room.host;
            room.disconnectedUser = room.guest;
            console.log(`[ONLINE] Guest ${room.guest} timed out (>6s) in Room ${roomCode}. ${room.host} wins by default!`);
        }
    }

    const bothSubmitted = !!(room.p1Moves && room.p2Moves);

    res.json({
        success: true,
        roomCode: room.roomCode,
        host: room.host,
        guest: room.guest,
        mapId: room.mapId,
        status: room.status,
        currentRound: room.currentRound,
        hostSubmitted: !!room.p1Moves,
        guestSubmitted: !!room.p2Moves,
        bothSubmitted,
        // Moves are secret until BOTH players submit for this round!
        p1Moves: bothSubmitted ? room.p1Moves : null,
        p2Moves: bothSubmitted ? room.p2Moves : null,
        p1HP: room.p1HP,
        p2HP: room.p2HP,
        winner: room.winner,
        disconnectedUser: room.disconnectedUser || null,
        rematchHost: room.rematchHost,
        rematchGuest: room.rematchGuest
    });
});

// SUBMIT MOVES
router.post("/room/submitMoves", (req, res) => {
    const { roomCode, username, moves, round } = req.body;
    const room = rooms.get(roomCode ? roomCode.toString().trim() : "");
    if (!room) {
        return res.json({ success: false, message: "Room not found" });
    }

    const parsedMoves = Array.isArray(moves) ? moves : JSON.parse(moves || "[]");

    if (username === room.host) {
        room.p1Moves = parsedMoves;
        console.log(`[ONLINE] Room ${roomCode} - ${username} (Host) submitted moves:`, parsedMoves);
    } else if (username === room.guest) {
        room.p2Moves = parsedMoves;
        console.log(`[ONLINE] Room ${roomCode} - ${username} (Guest) submitted moves:`, parsedMoves);
    } else {
        return res.json({ success: false, message: "User is not part of this room" });
    }

    const bothSubmitted = !!(room.p1Moves && room.p2Moves);
    if (bothSubmitted) {
        room.status = "round_complete";
        console.log(`[ONLINE] Room ${roomCode} - Both players submitted moves! Ready to simulate.`);
    }

    res.json({ success: true, bothSubmitted });
});

// ADVANCE TO NEXT ROUND
router.post("/room/nextRound", (req, res) => {
    const { roomCode, round, p1HP, p2HP } = req.body;
    const room = rooms.get(roomCode ? roomCode.toString().trim() : "");
    if (!room) {
        return res.json({ success: false, message: "Room not found" });
    }

    if (p1HP !== undefined) room.p1HP = parseInt(p1HP);
    if (p2HP !== undefined) room.p2HP = parseInt(p2HP);

    room.currentRound = parseInt(round) || (room.currentRound + 1);
    room.p1Moves = null;
    room.p2Moves = null;
    room.status = "playing";

    console.log(`[ONLINE] Room ${roomCode} advanced to Round ${room.currentRound}`);
    res.json({ success: true, room });
});

// FINISH MATCH
router.post("/room/finishMatch", (req, res) => {
    const { roomCode, winner } = req.body;
    const room = rooms.get(roomCode ? roomCode.toString().trim() : "");
    if (!room) {
        return res.json({ success: false, message: "Room not found" });
    }

    room.winner = winner;
    room.status = "finished";
    console.log(`[ONLINE] Room ${roomCode} finished. Winner: ${winner}`);

    res.json({ success: true });
});

// REMATCH
router.post("/room/rematch", (req, res) => {
    const { roomCode, username } = req.body;
    const room = rooms.get(roomCode ? roomCode.toString().trim() : "");
    if (!room) {
        return res.json({ success: false, message: "Room not found" });
    }

    if (username === room.host) room.rematchHost = true;
    if (username === room.guest) room.rematchGuest = true;

    if (room.rematchHost && room.rematchGuest) {
        // Reset for new match
        room.currentRound = 1;
        room.p1Moves = null;
        room.p2Moves = null;
        room.p1HP = 100;
        room.p2HP = 100;
        room.winner = null;
        room.status = "playing";
        room.rematchHost = false;
        room.rematchGuest = false;
        console.log(`[ONLINE] Room ${roomCode} rematch started!`);
    }

    res.json({ success: true, room });
});

// LEAVE / DISCONNECT ROOM
router.post("/room/leave", (req, res) => {
    const { roomCode, username } = req.body;
    const room = rooms.get(roomCode ? roomCode.toString().trim() : "");
    if (room) {
        const u = (username || "").toString().trim().toLowerCase();
        const isHost = room.host && u === room.host.toLowerCase();
        const isGuest = room.guest && u === room.guest.toLowerCase();

        if (room.status !== "finished" && room.guest) {
            // If match had 2 players, the other player wins by default!
            const remainingPlayer = isHost ? room.guest : room.host;
            const leaverName = isHost ? room.host : room.guest;
            room.status = "finished";
            room.winner = remainingPlayer;
            room.disconnectedUser = leaverName;
            console.log(`[ONLINE] ${leaverName} left Room ${roomCode}. ${remainingPlayer} wins by default!`);
            return res.json({ success: true, winner: remainingPlayer, message: `${leaverName} disconnected.` });
        }

        if (isHost) {
            rooms.delete(roomCode);
            console.log(`[ONLINE] Room ${roomCode} closed by host`);
        } else if (isGuest) {
            room.guest = null;
            room.status = "waiting";
            console.log(`[ONLINE] Guest left Room ${roomCode}`);
        }
    }
    res.json({ success: true });
});


// ---------------------------------------------------------------------
// ONLINE TOURNAMENTS
// ---------------------------------------------------------------------

// Helper: Determine starting round number
// 16 players => round 4 (Round of 16)
// 8 players => round 3 (Quarter Finals)
// 4 players => round 2 (Semi Finals)
// 2 players => round 1 (Finals)
function getStartingRound(playerCount) {
    if (playerCount >= 16) return 4;
    if (playerCount >= 8) return 3;
    if (playerCount >= 4) return 2;
    return 1;
}

// CREATE ONLINE TOURNAMENT
router.post("/tournament/create", (req, res) => {
    const { name, totalPlayers, host } = req.body;
    if (!name || !host) {
        return res.json({ success: false, message: "Tournament name and host required" });
    }

    const count = parseInt(totalPlayers) || 4;

    const sql = "INSERT INTO Tournaments (TournamentName, TotalPlayers) VALUES (?, ?)";
    db.query(sql, [name, count], (err, result) => {
        if (err) {
            console.error("❌ CREATE ONLINE TOURNAMENT DB ERROR:", err);
            return res.json({ success: false, message: "Database error" });
        }

        const tournamentId = result.insertId;
        const tournament = {
            tournamentId,
            code: tournamentId.toString(),
            name,
            totalPlayers: count,
            host,
            players: [host],
            status: "lobby", // "lobby", "in_progress", "completed"
            currentRound: getStartingRound(count),
            currentMatchIndex: 0,
            matches: [],
            winner: null,
            createdAt: Date.now()
        };

        tournaments.set(tournamentId, tournament);
        console.log(`[ONLINE TOURNAMENT] Created ID ${tournamentId}: "${name}" by ${host} (${count} players)`);

        res.json({ success: true, tournamentId, tournament });
    });
});

// JOIN ONLINE TOURNAMENT
router.post("/tournament/join", (req, res) => {
    const { tournamentId, username } = req.body;
    const tid = parseInt(tournamentId);
    const tournament = tournaments.get(tid);

    if (!tournament) {
        return res.json({ success: false, message: "Tournament not found" });
    }

    if (tournament.status !== "lobby") {
        return res.json({ success: false, message: "Tournament has already started" });
    }

    if (tournament.players.includes(username)) {
        return res.json({ success: true, tournament, message: "Already in tournament" });
    }

    if (tournament.players.length >= tournament.totalPlayers) {
        return res.json({ success: false, message: "Tournament is full" });
    }

    tournament.players.push(username);
    console.log(`[ONLINE TOURNAMENT] ${username} joined tournament ${tid} (${tournament.players.length}/${tournament.totalPlayers})`);

    res.json({ success: true, tournament });
});

// LIST OPEN ONLINE TOURNAMENTS
router.get("/tournament/list", (req, res) => {
    const list = [];
    for (const t of tournaments.values()) {
        if (t.status === "lobby") {
            list.push({
                tournamentId: t.tournamentId,
                name: t.name,
                totalPlayers: t.totalPlayers,
                currentPlayers: t.players.length,
                host: t.host,
                players: t.players,
                createdAt: t.createdAt
            });
        }
    }
    res.json(list);
});

// GET ONLINE TOURNAMENT STATUS
router.get("/tournament/status/:tournamentId", (req, res) => {
    const tid = parseInt(req.params.tournamentId);
    let tournament = tournaments.get(tid);

    if (!tournament) {
        // Fallback: check if exists in DB
        const sql = "SELECT * FROM Tournaments WHERE TournamentID = ?";
        db.query(sql, [tid], (err, rows) => {
            if (err || rows.length === 0) {
                return res.json({ success: false, message: "Tournament not found" });
            }
            const row = rows[0];
            tournament = {
                tournamentId: row.TournamentID,
                code: row.TournamentID.toString(),
                name: row.TournamentName,
                totalPlayers: row.TotalPlayers,
                host: "Host",
                players: [],
                status: "in_progress",
                currentRound: 1,
                currentMatchIndex: 0,
                matches: [],
                winner: null
            };
            tournaments.set(tid, tournament);
            return res.json({ success: true, tournament });
        });
        return;
    }

    const currentMatch = (tournament.matches && tournament.matches.length > tournament.currentMatchIndex)
        ? tournament.matches[tournament.currentMatchIndex]
        : null;

    res.json({
        success: true,
        tournamentId: tournament.tournamentId,
        name: tournament.name,
        totalPlayers: tournament.totalPlayers,
        host: tournament.host,
        players: tournament.players,
        status: tournament.status,
        currentRound: tournament.currentRound,
        currentMatchIndex: tournament.currentMatchIndex,
        matches: tournament.matches,
        currentMatch,
        winner: tournament.winner
    });
});

// START ONLINE TOURNAMENT (HOST ONLY or when full)
router.post("/tournament/start", (req, res) => {
    const { tournamentId, username } = req.body;
    const tid = parseInt(tournamentId);
    const tournament = tournaments.get(tid);

    if (!tournament) {
        return res.json({ success: false, message: "Tournament not found" });
    }

    if (tournament.players.length < 2) {
        return res.json({ success: false, message: "At least 2 players needed to start" });
    }

    // Shuffle players
    const shuffled = [...tournament.players];
    for (let i = shuffled.length - 1; i > 0; i--) {
        const j = Math.floor(Math.random() * (i + 1));
        [shuffled[i], shuffled[j]] = [shuffled[j], shuffled[i]];
    }

    tournament.matches = [];
    const matchInserts = [];
    const roundNumber = getStartingRound(shuffled.length);
    tournament.currentRound = roundNumber;

    for (let i = 0; i < shuffled.length; i += 2) {
        const p1 = shuffled[i];
        const p2 = shuffled[i + 1] || "BYE";
        const matchOrder = i / 2;
        const roomCode = `TRN-${tid}-${matchOrder}`;

        const matchObj = {
            player1: p1,
            player2: p2,
            winner: p2 === "BYE" ? p1 : "",
            roundNumber,
            matchOrder,
            roomCode
        };

        tournament.matches.push(matchObj);
        matchInserts.push([tid, p1, p2, matchObj.winner, roundNumber, matchOrder]);

        // Auto-create duel room for this match
        rooms.set(roomCode, {
            roomCode,
            host: p1,
            guest: p2,
            mapId: 0,
            status: "ready",
            currentRound: 1,
            p1Moves: null,
            p2Moves: null,
            p1HP: 100,
            p2HP: 100,
            winner: null,
            tournamentId: tid,
            tournamentMatchIndex: matchOrder
        });
    }

    tournament.currentMatchIndex = 0;
    tournament.status = "in_progress";

    // Save initial matches to MySQL
    const sql = "INSERT INTO TournamentMatches (TournamentID, Player1, Player2, Winner, RoundNumber, MatchOrder) VALUES ?";
    db.query(sql, [matchInserts], (err) => {
        if (err) {
            console.error("❌ DB ERROR INSERTING TOURNAMENT MATCHES:", err);
        } else {
            console.log(`[ONLINE TOURNAMENT] Round ${roundNumber} matches saved to DB for tournament ${tid}`);
        }
    });

    console.log(`[ONLINE TOURNAMENT] Tournament ${tid} started! Matches:`, tournament.matches);
    res.json({ success: true, tournament });
});

// REPORT MATCH RESULT & ADVANCE BRACKET
router.post("/tournament/reportMatch", (req, res) => {
    const { tournamentId, matchIndex, winner, roundNumber } = req.body;
    const tid = parseInt(tournamentId);
    const mIdx = parseInt(matchIndex);
    const tournament = tournaments.get(tid);

    if (!tournament) {
        return res.json({ success: false, message: "Tournament not found" });
    }

    if (tournament.matches && tournament.matches[mIdx]) {
        tournament.matches[mIdx].winner = winner;
    }

    // Update in MySQL DB
    const sql = `
        UPDATE TournamentMatches
        SET Winner = ?
        WHERE TournamentID = ? AND MatchOrder = ? AND RoundNumber = ?
    `;
    db.query(sql, [winner, tid, mIdx, roundNumber || tournament.currentRound], (err) => {
        if (err) {
            console.error("❌ DB UPDATE MATCH WINNER ERROR:", err);
        } else {
            console.log(`[ONLINE TOURNAMENT] Match ${mIdx} winner recorded: ${winner}`);
        }
    });

    // Check if all matches in this round have winners
    const allDone = tournament.matches.every(m => m.winner && m.winner.trim().length > 0);

    if (allDone) {
        const winners = tournament.matches.map(m => m.winner);
        console.log(`[ONLINE TOURNAMENT] Round ${tournament.currentRound} complete! Winners:`, winners);

        if (winners.length === 1) {
            // Champion crowned!
            tournament.winner = winners[0];
            tournament.status = "completed";
            console.log(`[ONLINE TOURNAMENT] 🏆 Champion is ${tournament.winner}!`);
            return res.json({ success: true, tournament, completed: true, champion: tournament.winner });
        } else {
            // Generate next round
            tournament.currentRound = tournament.currentRound - 1;
            tournament.matches = [];
            const nextRoundInserts = [];

            for (let i = 0; i < winners.length; i += 2) {
                const p1 = winners[i];
                const p2 = winners[i + 1] || "BYE";
                const matchOrder = i / 2;
                const roomCode = `TRN-${tid}-${matchOrder}`;

                const mObj = {
                    player1: p1,
                    player2: p2,
                    winner: p2 === "BYE" ? p1 : "",
                    roundNumber: tournament.currentRound,
                    matchOrder,
                    roomCode
                };

                tournament.matches.push(mObj);
                nextRoundInserts.push([tid, p1, p2, mObj.winner, tournament.currentRound, matchOrder]);

                // Create room for this next round match
                rooms.set(roomCode, {
                    roomCode,
                    host: p1,
                    guest: p2,
                    mapId: 0,
                    status: "ready",
                    currentRound: 1,
                    p1Moves: null,
                    p2Moves: null,
                    p1HP: 100,
                    p2HP: 100,
                    winner: null,
                    tournamentId: tid,
                    tournamentMatchIndex: matchOrder
                });
            }

            tournament.currentMatchIndex = 0;

            const insertSql = "INSERT INTO TournamentMatches (TournamentID, Player1, Player2, Winner, RoundNumber, MatchOrder) VALUES ?";
            db.query(insertSql, [nextRoundInserts], (err) => {
                if (err) console.error("❌ DB ERROR INSERTING NEXT ROUND MATCHES:", err);
                else console.log(`[ONLINE TOURNAMENT] Next round matches saved to DB for tournament ${tid}`);
            });

            return res.json({ success: true, tournament, nextRound: true });
        }
    } else {
        tournament.currentMatchIndex = mIdx + 1;
        return res.json({ success: true, tournament, nextMatch: true });
    }
});

module.exports = router;

