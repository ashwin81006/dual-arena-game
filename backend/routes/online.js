const express = require("express");
const router = express.Router();
const { verifyToken } = require('../middleware/auth');
const os = require("os");
const db = require("../db");

// In-memory state for active rooms
const rooms = new Map();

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
// SERVER INFO (public — no auth needed)
// ---------------------------------------------------------------------
router.get("/server-info", (req, res) => {
    res.json({
        status: "online",
        ips: getLocalIPs(),
        port: 3000,
        activeRooms: rooms.size
    });
});

// Apply JWT auth to all protected routes below
router.use(verifyToken);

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

module.exports = router;
