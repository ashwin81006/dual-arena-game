const express = require("express");
const router = express.Router();
const db = require("../db");


router.get("/rules", (req, res) => {


    db.query("CALL GetRules()", (err, result) => {
        if (err) {
            console.log(err);
            return res.send([]);
        }

        res.send(result[0][0]); // single object
    });
});

module.exports = router;
