const express = require("express");
const cors = require("cors");
const os = require("os");
require("dotenv").config();

const app = express();

app.use(cors());
app.use(express.json());
app.use(express.urlencoded({ extended: true }));

// Routes
app.use("/auth", require("./routes/auth"));
app.use("/match", require("./routes/match"));
app.use("/stats", require("./routes/stats"));
app.use("/tournament", require("./routes/tournament"));
app.use("/rules", require("./routes/rules"));
app.use("/online", require("./routes/online"));

const PORT = process.env.PORT || 3000;

app.listen(PORT, "0.0.0.0", () => {
    console.log(`===================================================`);
    console.log(`🎮 DUEL ARENA ONLINE SERVER RUNNING ON PORT ${PORT}`);
    console.log(`- Local URL:   http://localhost:${PORT}`);
    
    const nets = os.networkInterfaces();
    for (const name of Object.keys(nets)) {
        for (const net of nets[name]) {
            if (net.family === "IPv4" && !net.internal) {
                console.log(`- Network URL: http://${net.address}:${PORT} (For other devices)`);
            }
        }
    }
    console.log(`===================================================`);
});
