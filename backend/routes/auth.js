const express = require("express");
const router = express.Router();
const db = require("../db");
const jwt = require('jsonwebtoken');
const JWT_SECRET = process.env.JWT_SECRET || 'dev-secret';

// REGISTER
router.post("/register", (req, res) => {
    const { username, password } = req.body;
    const sql = "INSERT INTO Users (Username, Password) VALUES (?, ?)";
    db.query(sql, [username, password], (err, result) => {
        if (err) {
            res.send({ success: false, message: "Username already exists" });
        } else {
            res.send({ success: true });
        }
    });
});

// LOGIN — returns JWT token
router.post("/login", (req, res) => {
    const { username, password } = req.body;
    const sql = "SELECT * FROM Users WHERE Username=? AND Password=?";
    db.query(sql, [username, password], (err, result) => {
        if (err) {
            console.error("LOGIN DB ERROR:", err);
            return res.send({ success: false, message: "Database error" });
        }
        if (result.length > 0) {
            const token = jwt.sign({ username }, JWT_SECRET, { expiresIn: '24h' });
            res.send({ success: true, user: result[0], token });
        } else {
            res.send({ success: false, message: "Invalid credentials" });
        }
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
