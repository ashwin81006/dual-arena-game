const express = require("express");
const router = express.Router();
const os = require("os");
const db = require("../db");
const { verifyToken } = require("../middleware/auth");

const ROOM_TTL_MINUTES = 30;
const HEARTBEAT_TIMEOUT_SECONDS = 60;

let roomsTableReadyPromise = null;

function ensureRoomsTable() {
    if (!roomsTableReadyPromise) {
        roomsTableReadyPromise = db.query(`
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
            )
        `).catch((err) => {
            roomsTableReadyPromise = null;
            throw err;
        });
    }
    return roomsTableReadyPromise;
}

function formatRoomRow(r) {
    if (!r) return null;
    const bothSubmitted = !!(r.p1moves && r.p2moves);
    return {
        roomCode: r.roomcode,
        host: r.host,
        guest: r.guest || null,
        mapId: Number(r.mapid) || 0,
        status: r.status,
        currentRound: Number(r.currentround) || 1,
        hostSubmitted: !!r.p1moves,
        guestSubmitted: !!r.p2moves,
        bothSubmitted,
        // Moves remain hidden until BOTH players submit for this round
        p1Moves: bothSubmitted ? r.p1moves : null,
        p2Moves: bothSubmitted ? r.p2moves : null,
        p1HP: Number(r.p1hp),
        p2HP: Number(r.p2hp),
        winner: r.winner || null,
        disconnectedUser: r.disconnecteduser || null
    };
}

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
router.get("/server-info", async (req, res) => {
    let activeRooms = 0;
    try {
        await ensureRoomsTable();
        const { rows } = await db.query("SELECT COUNT(*)::int AS cnt FROM Rooms");
        activeRooms = rows[0]?.cnt || 0;
    } catch (err) {
        console.error("[ONLINE] server-info room count error:", err.message);
    }

    res.json({
        status: "online",
        ips: getLocalIPs(),
        port: Number(process.env.PORT) || 3000,
        activeRooms
    });
});

// Apply JWT auth to all protected routes below
router.use(verifyToken);

// ---------------------------------------------------------------------
// 1V1 DUEL ROOMS (PostgreSQL-backed for serverless & multi-instance safety)
// ---------------------------------------------------------------------

// CREATE ROOM
router.post("/room/create", async (req, res) => {
    const { host, mapId } = req.body;
    if (!host) {
        return res.json({ success: false, message: "Host username required" });
    }

    try {
        await ensureRoomsTable();

        // Opportunistic cleanup of stale rooms (>30 min inactive)
        await db.query(
            `DELETE FROM Rooms
             WHERE GREATEST(CreatedAt, COALESCE(HostLastSeen, CreatedAt), COALESCE(GuestLastSeen, CreatedAt))
                   < NOW() - ($1::int * INTERVAL '1 minute')`,
            [ROOM_TTL_MINUTES]
        );

        const parsedMapId = parseInt(mapId, 10) || 0;
        let createdRoom = null;

        for (let attempt = 0; attempt < 15; attempt++) {
            const candidateCode = Math.floor(1000 + Math.random() * 9000).toString();
            const { rows } = await db.query(
                `INSERT INTO Rooms (RoomCode, Host, MapID, Status, CurrentRound, P1HP, P2HP, CreatedAt, HostLastSeen)
                 VALUES ($1, $2, $3, 'waiting', 1, 100, 100, NOW(), NOW())
                 ON CONFLICT (RoomCode) DO NOTHING
                 RETURNING *`,
                [candidateCode, host, parsedMapId]
            );
            if (rows.length > 0) {
                createdRoom = rows[0];
                break;
            }
        }

        if (!createdRoom) {
            return res.status(500).json({ success: false, message: "Could not allocate a unique room code" });
        }

        const room = formatRoomRow(createdRoom);
        console.log(`[ONLINE] Room ${room.roomCode} created by ${host}`);
        res.json({ success: true, roomCode: room.roomCode, room });
    } catch (err) {
        console.error("[ONLINE] Create room error:", err);
        res.status(500).json({ success: false, message: "Database error" });
    }
});

// JOIN ROOM
router.post("/room/join", async (req, res) => {
    const { guest, roomCode } = req.body;
    if (!guest || !roomCode) {
        return res.json({ success: false, message: "Guest username and roomCode required" });
    }

    const code = roomCode.toString().trim();
    const guestTrimmed = guest.toString().trim();

    try {
        await ensureRoomsTable();

        const { rows } = await db.query(
            `UPDATE Rooms
             SET Guest = $1, Status = 'ready', GuestLastSeen = NOW()
             WHERE RoomCode = $2
               AND Status = 'waiting'
               AND LOWER(Host) != LOWER($1)
             RETURNING *`,
            [guestTrimmed, code]
        );

        if (rows.length === 0) {
            const existingRes = await db.query("SELECT Host, Status FROM Rooms WHERE RoomCode = $1", [code]);
            if (existingRes.rows.length === 0) {
                return res.json({ success: false, message: "Room not found" });
            }
            const existing = existingRes.rows[0];
            if (existing.status !== "waiting") {
                return res.json({ success: false, message: "Room is already in progress or full" });
            }
            if (existing.host && existing.host.toLowerCase() === guestTrimmed.toLowerCase()) {
                return res.json({ success: false, message: "Cannot join your own room with the same username" });
            }
            return res.json({ success: false, message: "Could not join room" });
        }

        const room = formatRoomRow(rows[0]);
        console.log(`[ONLINE] ${guestTrimmed} joined Room ${code} with host ${room.host}`);
        res.json({ success: true, room });
    } catch (err) {
        console.error("[ONLINE] Join room error:", err);
        res.status(500).json({ success: false, message: "Database error" });
    }
});

// GET ROOM STATUS
router.get("/room/status/:roomCode", async (req, res) => {
    const roomCode = req.params.roomCode.toString().trim();
    const { user, isHost } = req.query;

    try {
        await ensureRoomsTable();

        let roomRow = null;
        if (isHost === "true") {
            const { rows } = await db.query(
                `UPDATE Rooms
                 SET HostLastSeen = NOW()
                 WHERE RoomCode = $1
                 RETURNING *,
                           EXTRACT(EPOCH FROM (NOW() - HostLastSeen)) AS host_idle_sec,
                           EXTRACT(EPOCH FROM (NOW() - GuestLastSeen)) AS guest_idle_sec`,
                [roomCode]
            );
            roomRow = rows[0];
        } else if (isHost === "false") {
            const { rows } = await db.query(
                `UPDATE Rooms
                 SET GuestLastSeen = NOW()
                 WHERE RoomCode = $1
                 RETURNING *,
                           EXTRACT(EPOCH FROM (NOW() - HostLastSeen)) AS host_idle_sec,
                           EXTRACT(EPOCH FROM (NOW() - GuestLastSeen)) AS guest_idle_sec`,
                [roomCode]
            );
            roomRow = rows[0];
        } else if (user) {
            const u = user.toString().trim();
            const { rows } = await db.query(
                `UPDATE Rooms
                 SET HostLastSeen = CASE WHEN LOWER(Host) = LOWER($2) THEN NOW() ELSE HostLastSeen END,
                     GuestLastSeen = CASE WHEN Guest IS NOT NULL AND LOWER(Guest) = LOWER($2) THEN NOW() ELSE GuestLastSeen END
                 WHERE RoomCode = $1
                 RETURNING *,
                           EXTRACT(EPOCH FROM (NOW() - HostLastSeen)) AS host_idle_sec,
                           EXTRACT(EPOCH FROM (NOW() - GuestLastSeen)) AS guest_idle_sec`,
                [roomCode, u]
            );
            roomRow = rows[0];
        } else {
            const { rows } = await db.query(
                `SELECT *,
                        EXTRACT(EPOCH FROM (NOW() - HostLastSeen)) AS host_idle_sec,
                        EXTRACT(EPOCH FROM (NOW() - GuestLastSeen)) AS guest_idle_sec
                 FROM Rooms
                 WHERE RoomCode = $1`,
                [roomCode]
            );
            roomRow = rows[0];
        }

        if (!roomRow) {
            return res.json({ success: false, message: "Room not found" });
        }

        // Heartbeat timeout detection: 60s grace period for mobile OS background suspension
        if (roomRow.guest && roomRow.status !== "finished") {
            const hostIdle = Number(roomRow.host_idle_sec);
            const guestIdle = Number(roomRow.guest_idle_sec);

            if (roomRow.hostlastseen && Number.isFinite(hostIdle) && hostIdle > HEARTBEAT_TIMEOUT_SECONDS) {
                const { rows: timedOut } = await db.query(
                    `UPDATE Rooms
                     SET Status = 'finished', Winner = Guest, DisconnectedUser = Host
                     WHERE RoomCode = $1 AND Status != 'finished'
                     RETURNING *`,
                    [roomCode]
                );
                if (timedOut[0]) {
                    roomRow = timedOut[0];
                    console.log(`[ONLINE] Host ${roomRow.host} timed out (>60s) in Room ${roomCode}. ${roomRow.guest} wins by default!`);
                }
            } else if (roomRow.guestlastseen && Number.isFinite(guestIdle) && guestIdle > HEARTBEAT_TIMEOUT_SECONDS) {
                const { rows: timedOut } = await db.query(
                    `UPDATE Rooms
                     SET Status = 'finished', Winner = Host, DisconnectedUser = Guest
                     WHERE RoomCode = $1 AND Status != 'finished'
                     RETURNING *`,
                    [roomCode]
                );
                if (timedOut[0]) {
                    roomRow = timedOut[0];
                    console.log(`[ONLINE] Guest ${roomRow.guest} timed out (>60s) in Room ${roomCode}. ${roomRow.host} wins by default!`);
                }
            }
        }

        res.json({
            success: true,
            ...formatRoomRow(roomRow)
        });
    } catch (err) {
        console.error("[ONLINE] Room status error:", err);
        res.status(500).json({ success: false, message: "Database error" });
    }
});

// SUBMIT MOVES
router.post("/room/submitMoves", async (req, res) => {
    const { roomCode, username, moves, isHost } = req.body;
    const code = roomCode ? roomCode.toString().trim() : "";

    let parsedMoves;
    try {
        parsedMoves = Array.isArray(moves) ? moves : JSON.parse(moves || "[]");
    } catch (parseErr) {
        return res.status(400).json({ success: false, message: "Invalid moves JSON" });
    }
    if (!Array.isArray(parsedMoves)) {
        return res.status(400).json({ success: false, message: "Moves must be an array" });
    }

    try {
        await ensureRoomsTable();

        const { rows } = await db.query("SELECT * FROM Rooms WHERE RoomCode = $1", [code]);
        const room = rows[0];
        if (!room) {
            return res.json({ success: false, message: "Room not found" });
        }

        const u = (username || "").toString().trim();
        const matchesHost = !!(room.host && u.toLowerCase() === room.host.toLowerCase());
        const matchesGuest = !!(room.guest && u.toLowerCase() === room.guest.toLowerCase());
        const hostSameAsGuest = !!(room.host && room.guest && room.host.toLowerCase() === room.guest.toLowerCase());

        if (!matchesHost && !matchesGuest) {
            return res.json({ success: false, message: "User is not part of this room" });
        }

        let assignToHost;
        if (typeof isHost === "boolean") {
            assignToHost = isHost;
        } else if (hostSameAsGuest) {
            assignToHost = !room.p1moves;
        } else {
            assignToHost = matchesHost;
        }

        const movesJson = JSON.stringify(parsedMoves);
        let updatedRow;

        if (assignToHost) {
            const up = await db.query(
                `UPDATE Rooms
                 SET P1Moves = $1::jsonb,
                     HostLastSeen = NOW(),
                     Status = CASE WHEN P2Moves IS NOT NULL THEN 'round_complete' ELSE Status END
                 WHERE RoomCode = $2
                 RETURNING (P1Moves IS NOT NULL AND P2Moves IS NOT NULL) AS both_submitted`,
                [movesJson, code]
            );
            updatedRow = up.rows[0];
            console.log(`[ONLINE] Room ${code} - ${u} (Host) submitted moves:`, parsedMoves);
        } else {
            const up = await db.query(
                `UPDATE Rooms
                 SET P2Moves = $1::jsonb,
                     GuestLastSeen = NOW(),
                     Status = CASE WHEN P1Moves IS NOT NULL THEN 'round_complete' ELSE Status END
                 WHERE RoomCode = $2
                 RETURNING (P1Moves IS NOT NULL AND P2Moves IS NOT NULL) AS both_submitted`,
                [movesJson, code]
            );
            updatedRow = up.rows[0];
            console.log(`[ONLINE] Room ${code} - ${u} (Guest) submitted moves:`, parsedMoves);
        }

        const bothSubmitted = !!(updatedRow && updatedRow.both_submitted);
        if (bothSubmitted) {
            console.log(`[ONLINE] Room ${code} - Both players submitted moves! Ready to simulate.`);
        }

        res.json({ success: true, bothSubmitted });
    } catch (err) {
        console.error("[ONLINE] Submit moves error:", err);
        res.status(500).json({ success: false, message: "Database error" });
    }
});

// ADVANCE TO NEXT ROUND
router.post("/room/nextRound", async (req, res) => {
    const { roomCode, round, p1HP, p2HP } = req.body;
    const code = roomCode ? roomCode.toString().trim() : "";

    const parsedP1HP = p1HP !== undefined && p1HP !== null ? parseInt(p1HP, 10) : null;
    const parsedP2HP = p2HP !== undefined && p2HP !== null ? parseInt(p2HP, 10) : null;
    const parsedRound = round !== undefined && round !== null ? parseInt(round, 10) : null;

    try {
        await ensureRoomsTable();

        const { rows } = await db.query(
            `UPDATE Rooms
             SET P1HP = COALESCE($2, P1HP),
                 P2HP = COALESCE($3, P2HP),
                 CurrentRound = COALESCE($4, CurrentRound + 1),
                 P1Moves = NULL,
                 P2Moves = NULL,
                 Status = 'playing'
             WHERE RoomCode = $1 AND Status != 'finished'
             RETURNING *`,
            [
                code,
                Number.isFinite(parsedP1HP) ? parsedP1HP : null,
                Number.isFinite(parsedP2HP) ? parsedP2HP : null,
                Number.isFinite(parsedRound) && parsedRound > 0 ? parsedRound : null
            ]
        );

        let roomRow = rows[0];
        if (!roomRow) {
            const existing = await db.query("SELECT * FROM Rooms WHERE RoomCode = $1", [code]);
            if (existing.rows.length === 0) {
                return res.json({ success: false, message: "Room not found" });
            }
            roomRow = existing.rows[0];
        } else {
            console.log(`[ONLINE] Room ${code} advanced to Round ${roomRow.currentround}`);
        }

        res.json({ success: true, room: formatRoomRow(roomRow) });
    } catch (err) {
        console.error("[ONLINE] nextRound error:", err);
        res.status(500).json({ success: false, message: "Database error" });
    }
});

// FINISH MATCH
router.post("/room/finishMatch", async (req, res) => {
    const { roomCode, winner } = req.body;
    const code = roomCode ? roomCode.toString().trim() : "";

    try {
        await ensureRoomsTable();

        const { rows } = await db.query(
            `UPDATE Rooms
             SET Winner = $2, Status = 'finished'
             WHERE RoomCode = $1
             RETURNING RoomCode`,
            [code, winner]
        );

        if (rows.length === 0) {
            return res.json({ success: false, message: "Room not found" });
        }

        console.log(`[ONLINE] Room ${code} finished. Winner: ${winner}`);
        res.json({ success: true });
    } catch (err) {
        console.error("[ONLINE] finishMatch error:", err);
        res.status(500).json({ success: false, message: "Database error" });
    }
});

// LEAVE / DISCONNECT ROOM
router.post("/room/leave", async (req, res) => {
    const { roomCode, username, isHost: bodyIsHost } = req.body;
    const code = roomCode ? roomCode.toString().trim() : "";

    try {
        await ensureRoomsTable();

        const { rows } = await db.query("SELECT * FROM Rooms WHERE RoomCode = $1", [code]);
        const room = rows[0];

        if (room) {
            const u = (username || "").toString().trim().toLowerCase();
            const isHost = typeof bodyIsHost === "boolean" ? bodyIsHost : !!(room.host && u === room.host.toLowerCase());
            const isGuest = typeof bodyIsHost === "boolean" ? !bodyIsHost : !!(room.guest && u === room.guest.toLowerCase());

            if (room.status !== "finished" && room.guest) {
                const remainingPlayer = isHost ? room.guest : room.host;
                const leaverName = isHost ? room.host : room.guest;

                await db.query(
                    `UPDATE Rooms
                     SET Status = 'finished', Winner = $2, DisconnectedUser = $3
                     WHERE RoomCode = $1`,
                    [code, remainingPlayer, leaverName]
                );

                console.log(`[ONLINE] ${leaverName} left Room ${code}. ${remainingPlayer} wins by default!`);
                return res.json({ success: true, winner: remainingPlayer, message: `${leaverName} disconnected.` });
            }

            if (isHost) {
                await db.query("DELETE FROM Rooms WHERE RoomCode = $1", [code]);
                console.log(`[ONLINE] Room ${code} closed by host`);
            } else if (isGuest) {
                await db.query(
                    "UPDATE Rooms SET Guest = NULL, GuestLastSeen = NULL, Status = 'waiting' WHERE RoomCode = $1",
                    [code]
                );
                console.log(`[ONLINE] Guest left Room ${code}`);
            }
        }

        res.json({ success: true });
    } catch (err) {
        console.error("[ONLINE] leave error:", err);
        res.status(500).json({ success: false, message: "Database error" });
    }
});

module.exports = router;
