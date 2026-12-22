const { Pool } = require("pg");

const connectionString = process.env.DATABASE_URL;
const useSsl = process.env.DB_SSL === "true" ||
    (connectionString && (connectionString.includes("sslmode=require") || connectionString.includes("neon.tech")));
const maxConnections = Number(process.env.DB_POOL_MAX) || (process.env.VERCEL ? 5 : 10);

const poolConfig = connectionString
    ? {
        connectionString,
        max: maxConnections,
        idleTimeoutMillis: 30000,
        connectionTimeoutMillis: 10000,
        ...(useSsl ? { ssl: { rejectUnauthorized: false } } : {})
    }
    : {
        host: process.env.DB_HOST || "localhost",
        port: Number(process.env.DB_PORT) || 5432,
        user: process.env.DB_USER || "postgres",
        password: process.env.DB_PASSWORD || "postgres",
        database: process.env.DB_NAME || "DuelArenaDB",
        max: maxConnections,
        idleTimeoutMillis: 30000,
        connectionTimeoutMillis: 10000,
        ...(useSsl ? { ssl: { rejectUnauthorized: false } } : {})
    };

const pool = new Pool(poolConfig);

pool.on("error", (err) => {
    console.error("Unexpected PostgreSQL pool error:", err.message);
});

if (!process.env.VERCEL) {
    pool.connect()
        .then(async (client) => {
            console.log("PostgreSQL Pool Connected");
            try {
                await client.query("ALTER TABLE Users ALTER COLUMN Password TYPE VARCHAR(255)");
            } catch (err) {
                if (err.code !== "42P01") {
                    console.warn("⚠️ Users.Password schema check:", err.message);
                }
            } finally {
                client.release();
            }
        })
        .catch((err) => {
            console.error("❌ PostgreSQL Pool Error:", err.message);
        });
}

module.exports = pool;
