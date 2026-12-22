const os = require("os");
const app = require("./app");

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
