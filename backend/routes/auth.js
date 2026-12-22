const express = require("express");
const router = express.Router();
const bcrypt = require("bcryptjs");
const jwt = require("jsonwebtoken");
const db = require("../db");
const { getJwtSecret } = require("../config");

const BCRYPT_ROUNDS = 10;

// REGISTER
router.post("/register", async (req, res) => {
    const username = (req.body.username || "").trim();
    const password = req.body.password || "";

    if (!username || !password) {
        return res.json({ success: false, message: "Username and password are required" });
    }

    try {
        const hashedPassword = await bcrypt.hash(password, BCRYPT_ROUNDS);
        const { rows } = await db.query(
            'INSERT INTO Users (Username, Password) VALUES ($1, $2) RETURNING UserID AS "UserID"',
            [username, hashedPassword]
        );
        if (rows[0]) {
            await db.query(
                "INSERT INTO PlayerStats (UserID) VALUES ($1) ON CONFLICT (UserID) DO NOTHING",
                [rows[0].UserID]
            );
        }
        res.json({ success: true });
    } catch (err) {
        if (err.code === "23505") {
            return res.json({ success: false, message: "Username already exists" });
        }
        console.error("REGISTER ERROR:", err);
        res.status(500).json({ success: false, message: "Server error" });
    }
});

// LOGIN — verifies bcrypt hash (with seamless upgrade for legacy plaintext rows) and returns JWT
router.post("/login", async (req, res) => {
    const username = (req.body.username || "").trim();
    const password = req.body.password || "";

    if (!username || !password) {
        return res.json({ success: false, message: "Username and password are required" });
    }

    try {
        const { rows } = await db.query(
            'SELECT UserID AS "UserID", Username AS "Username", Password AS "Password" FROM Users WHERE Username = $1',
            [username]
        );

        if (!rows || rows.length === 0) {
            return res.json({ success: false, message: "Invalid credentials" });
        }

        const user = rows[0];
        const stored = user.Password || "";
        const isBcryptHash = stored.startsWith("$2a$") || stored.startsWith("$2b$") || stored.startsWith("$2y$");

        let valid = false;
        if (isBcryptHash) {
            valid = await bcrypt.compare(password, stored);
        } else {
            // Legacy plaintext match — upgrade to bcrypt immediately on success
            valid = password === stored;
            if (valid) {
                const upgradedHash = await bcrypt.hash(password, BCRYPT_ROUNDS);
                db.query("UPDATE Users SET Password = $1 WHERE UserID = $2", [upgradedHash, user.UserID])
                    .catch((upErr) => console.error("Password hash upgrade failed:", upErr.message));
            }
        }

        if (!valid) {
            return res.json({ success: false, message: "Invalid credentials" });
        }

        const token = jwt.sign({ username: user.Username }, getJwtSecret(), { expiresIn: "24h" });
        res.json({
            success: true,
            user: { UserID: user.UserID, Username: user.Username },
            token
        });
    } catch (err) {
        console.error("LOGIN ERROR:", err);
        res.status(500).json({ success: false, message: "Database error" });
    }
});

// GET ALL USERS
router.get("/users", async (req, res) => {
    try {
        const { rows } = await db.query('SELECT Username AS "Username" FROM Users');
        res.send(rows);
    } catch (err) {
        console.log("FETCH USERS ERROR:", err);
        res.send([]);
    }
});

module.exports = router;
