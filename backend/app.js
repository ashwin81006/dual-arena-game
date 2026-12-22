const express = require("express");
const cors = require("cors");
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
    const swaggerHtml = `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8" />
  <title>Duel Arena API Docs</title>
  <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css" />
</head>
<body>
  <div id="swagger-ui"></div>
  <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
  <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-standalone-preset.js"></script>
  <script>
    window.onload = function () {
      SwaggerUIBundle({
        url: "/api-docs.json",
        dom_id: "#swagger-ui",
        presets: [SwaggerUIBundle.presets.apis, SwaggerUIStandalonePreset],
        layout: "StandaloneLayout"
      });
    };
  </script>
</body>
</html>`;

    app.get(["/api-docs", "/api-docs/"], (req, res) => res.type("html").send(swaggerHtml));
    app.get("/api-docs.json", (req, res) => res.json(swaggerSpec));
}

// Routes
app.use("/auth", require("./routes/auth"));
app.use("/match", require("./routes/match"));
app.use("/stats", require("./routes/stats"));
app.use("/rules", require("./routes/rules"));
app.use("/online", require("./routes/online"));

module.exports = app;
