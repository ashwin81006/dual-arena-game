const isProduction = process.env.NODE_ENV === "production";

function getJwtSecret() {
    if (process.env.JWT_SECRET && process.env.JWT_SECRET.trim().length > 0) {
        return process.env.JWT_SECRET.trim();
    }
    if (isProduction) {
        throw new Error("FATAL: JWT_SECRET environment variable must be set when NODE_ENV=production");
    }
    return "dev-secret";
}

module.exports = { getJwtSecret, isProduction };
