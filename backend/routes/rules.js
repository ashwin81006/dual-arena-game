const express = require("express");
const router = express.Router();
const db = require("../db");

function handleGetRules(req, res) {
    db.query("CALL GetRules()", (err, result) => {
        if (err) {
            console.error("❌ GetRules error:", err);
            return res.status(500).json({ error: "Database error" });
        }

        const rule = result && result[0] && result[0][0] ? result[0][0] : {
            Title: "1v1 Battle Rules",
            LeftText: "Light Attack beats Block.\nHeavy Attack beats Light Attack.\nBlock deflects Heavy Attack.",
            RightText: "Choose 3 moves each round.\nFirst player to 0 HP loses."
        };
        res.json(rule);
    });
}

router.get("/rules", handleGetRules);
router.get("/:type", handleGetRules);

module.exports = router;
