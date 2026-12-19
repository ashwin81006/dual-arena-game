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
        const sql = "INSERT INTO Users (Username, Password) VALUES (?, ?)";
        db.query(sql, [username, hashedPassword], (err) => {
            if (err) {
                return res.json({ success: false, message: "Username already exists" });
            }
            res.json({ success: true });
        });
    } catch (err) {
        console.error("REGISTER ERROR:", err);
        res.status(500).json({ success: false, message: "Server error" });
    }
});

// LOGIN — verifies bcrypt hash (with seamless upgrade for legacy plaintext rows) and returns JWT
router.post("/login", (req, res) => {
    const username = (req.body.username || "").trim();
    const password = req.body.password || "";

    if (!username || !password) {
        return res.json({ success: false, message: "Username and password are required" });
    }

    const sql = "SELECT UserID, Username, Password FROM Users WHERE Username = ?";
    db.query(sql, [username], async (err, result) => {
        if (err) {
            console.error("LOGIN DB ERROR:", err);
            return res.status(500).json({ success: false, message: "Database error" });
        }

        if (!result || result.length === 0) {
            return res.json({ success: false, message: "Invalid credentials" });
        }

        const user = result[0];
        const stored = user.Password || "";
        const isBcryptHash = stored.startsWith("$2a$") || stored.startsWith("$2b$") || stored.startsWith("$2y$");

        let valid = false;
        try {
            if (isBcryptHash) {
                valid = await bcrypt.compare(password, stored);
            } else {
                // Legacy plaintext match — upgrade to bcrypt immediately on success
                valid = password === stored;
                if (valid) {
                    const upgradedHash = await bcrypt.hash(password, BCRYPT_ROUNDS);
                    db.query("UPDATE Users SET Password = ? WHERE UserID = ?", [upgradedHash, user.UserID], (upErr) => {
                        if (upErr) console.error("Password hash upgrade failed:", upErr.message);
                    });
                }
            }
        } catch (cmpErr) {
            console.error("LOGIN COMPARE ERROR:", cmpErr);
            return res.status(500).json({ success: false, message: "Authentication error" });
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
    });
});

// GET ALL USERS
router.get("/users", (req, res) => {
    const sql = "SELECT Username FROM Users";
    db.query(sql, (err, result) => {
        if (err) {
            console.log("FETCH USERS ERROR:", err);
            res.send([]);
        } else {
            res.send(result);
        }
    });
});

module.exports = router;
