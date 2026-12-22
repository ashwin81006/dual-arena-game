const express = require("express");
const cors = require("cors");
const swaggerUi = require("swagger-ui-express");
require("dotenv").config();

const swaggerSpec = require("./swagger");
const { getJwtSecret, isProduction } = require("./config");

// Fail fast on startup if production is missing JWT_SECRET
getJwtSecret();

const app = express();

app.use(cors());
app.use(express.json());
app.use(express.urlencoded({ extended: true }));

// Healthcheck & root endpoint
app.get("/", (req, res) => {
    res.json({ status: "ok", service: "Duel Arena API" });
});

app.get("/health", (req, res) => {
    res.json({ status: "ok", uptime: Math.floor(process.uptime()) });
});

// Gate Swagger Docs in production unless explicitly enabled
if (!isProduction || process.env.ENABLE_SWAGGER === "true") {
    app.use("/api-docs", swaggerUi.serve, swaggerUi.setup(swaggerSpec));
    app.get("/api-docs.json", (req, res) => res.json(swaggerSpec));
}

// Routes
app.use("/auth", require("./routes/auth"));
app.use("/match", require("./routes/match"));
app.use("/stats", require("./routes/stats"));
app.use("/rules", require("./routes/rules"));
app.use("/online", require("./routes/online"));

module.exports = app;
