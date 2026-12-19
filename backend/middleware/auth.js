const jwt = require("jsonwebtoken");
const { getJwtSecret } = require("../config");

function verifyToken(req, res, next) {
    const authHeader = req.headers["authorization"];
    if (!authHeader) return res.status(401).json({ success: false, message: "No token provided" });
    const token = authHeader.split(" ")[1]; // Expect "Bearer <token>"
    if (!token) return res.status(401).json({ success: false, message: "Malformed token" });

    jwt.verify(token, getJwtSecret(), (err, decoded) => {
        if (err) return res.status(403).json({ success: false, message: "Invalid token" });
        req.user = decoded.username;
        next();
    });
}

module.exports = { verifyToken };
