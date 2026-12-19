const mysql = require("mysql2");

const poolConfig = {
    host: process.env.DB_HOST || "localhost",
    port: Number(process.env.DB_PORT) || 3306,
    user: process.env.DB_USER || "ashwin",
    password: process.env.DB_PASSWORD || "ashwin123",
    database: process.env.DB_NAME || "DuelArenaDB",
    waitForConnections: true,
    connectionLimit: 10,
    queueLimit: 0,
    enableKeepAlive: true,
    keepAliveInitialDelay: 10000
};

if (process.env.DB_SSL === "true") {
    poolConfig.ssl = { rejectUnauthorized: false };
}

const db = mysql.createPool(poolConfig);

db.getConnection((err, connection) => {
    if (err) {
        console.error("❌ MySQL Pool Error:", err.message);
    } else {
        console.log("MySQL Pool Connected");
        connection.query("ALTER TABLE Users MODIFY COLUMN Password VARCHAR(255)", (alterErr) => {
            if (alterErr) {
                console.warn("⚠️ Users.Password schema check:", alterErr.message);
            }
            connection.release();
        });
    }
});

module.exports = db;
