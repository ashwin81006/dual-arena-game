const express = require("express");
const router = express.Router();
const db = require("../db");

async function handleGetRules(req, res) {
    try {
        const { rows } = await db.query(
            'SELECT RuleType AS "RuleType", Title AS "Title", LeftText AS "LeftText", RightText AS "RightText" FROM Rules WHERE RuleType = $1 LIMIT 1',
            ["1v1"]
        );

        const rule = rows && rows[0] ? rows[0] : {
            Title: "1v1 Battle Rules",
            LeftText: "Light Attack beats Block.\nHeavy Attack beats Light Attack.\nBlock deflects Heavy Attack.",
            RightText: "Choose 3 moves each round.\nFirst player to 0 HP loses."
        };
        res.json(rule);
    } catch (err) {
        console.error("❌ GetRules error:", err);
        res.status(500).json({ error: "Database error" });
    }
}

router.get("/rules", handleGetRules);
router.get("/:type", handleGetRules);

module.exports = router;
