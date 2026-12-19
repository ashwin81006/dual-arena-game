const swaggerSpec = {
    openapi: "3.0.3",
    info: {
        title: "Duel Arena API",
        version: "1.0.0",
        description: "Backend REST API for Duel Arena (Authentication, 1v1 Online Rooms, Match History, Stats, and Rules)."
    },
    servers: [
        {
            url: "http://localhost:3000",
            description: "Local Development Server"
        }
    ],
    components: {
        securitySchemes: {
            bearerAuth: {
                type: "http",
                scheme: "bearer",
                bearerFormat: "JWT",
                description: "JWT token returned by POST /auth/login"
            }
        },
        schemas: {
            AuthCredentials: {
                type: "object",
                required: ["username", "password"],
                properties: {
                    username: { type: "string", example: "aashy" },
                    password: { type: "string", example: "123" }
                }
            },
            CreateRoomRequest: {
                type: "object",
                required: ["host"],
                properties: {
                    host: { type: "string", example: "aashy" },
                    mapId: { type: "integer", example: 0 }
                }
            },
            JoinRoomRequest: {
                type: "object",
                required: ["guest", "roomCode"],
                properties: {
                    guest: { type: "string", example: "ashy" },
                    roomCode: { type: "string", example: "4587" }
                }
            },
            SubmitMovesRequest: {
                type: "object",
                required: ["roomCode", "username", "moves"],
                properties: {
                    roomCode: { type: "string", example: "4587" },
                    username: { type: "string", example: "aashy" },
                    moves: {
                        type: "array",
                        items: { type: "integer" },
                        example: [0, 1, 2]
                    },
                    round: { type: "integer", example: 1 }
                }
            },
            NextRoundRequest: {
                type: "object",
                required: ["roomCode"],
                properties: {
                    roomCode: { type: "string", example: "4587" },
                    round: { type: "integer", example: 2 },
                    p1HP: { type: "integer", example: 80 },
                    p2HP: { type: "integer", example: 65 }
                }
            },
            FinishMatchRequest: {
                type: "object",
                required: ["roomCode", "winner"],
                properties: {
                    roomCode: { type: "string", example: "4587" },
                    winner: { type: "string", example: "aashy" }
                }
            },
            RoomActionRequest: {
                type: "object",
                required: ["roomCode", "username"],
                properties: {
                    roomCode: { type: "string", example: "4587" },
                    username: { type: "string", example: "aashy" }
                }
            }
        }
    },
    tags: [
        { name: "Auth", description: "User registration, login, and user listing" },
        { name: "Online 1v1", description: "Real-time 1v1 room management & combat sync" },
        { name: "Match", description: "Persistent match & round storage" },
        { name: "Stats", description: "Leaderboards, win rates, and player statistics" },
        { name: "Rules", description: "Game rules lookup" }
    ],
    paths: {
        "/auth/register": {
            post: {
                tags: ["Auth"],
                summary: "Register a new player",
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/AuthCredentials" } } }
                },
                responses: {
                    200: { description: "Registration result ({ success: true } or error message)" }
                }
            }
        },
        "/auth/login": {
            post: {
                tags: ["Auth"],
                summary: "Login and obtain a JWT token",
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/AuthCredentials" } } }
                },
                responses: {
                    200: { description: "Login result with JWT token and user object" }
                }
            }
        },
        "/auth/users": {
            get: {
                tags: ["Auth"],
                summary: "List all registered usernames",
                responses: {
                    200: { description: "Array of registered users" }
                }
            }
        },
        "/online/server-info": {
            get: {
                tags: ["Online 1v1"],
                summary: "Check server health, local IPs, and active rooms",
                responses: {
                    200: { description: "Server status JSON" }
                }
            }
        },
        "/online/room/create": {
            post: {
                tags: ["Online 1v1"],
                summary: "Create a 4-digit 1v1 duel room",
                security: [{ bearerAuth: [] }],
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/CreateRoomRequest" } } }
                },
                responses: {
                    200: { description: "Created room with 4-digit roomCode" }
                }
            }
        },
        "/online/room/join": {
            post: {
                tags: ["Online 1v1"],
                summary: "Join an open 1v1 duel room by code",
                security: [{ bearerAuth: [] }],
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/JoinRoomRequest" } } }
                },
                responses: {
                    200: { description: "Joined room state" }
                }
            }
        },
        "/online/room/list": {
            get: {
                tags: ["Online 1v1"],
                summary: "List all open 1v1 rooms waiting for an opponent",
                security: [{ bearerAuth: [] }],
                responses: {
                    200: { description: "Array of waiting rooms" }
                }
            }
        },
        "/online/room/status/{roomCode}": {
            get: {
                tags: ["Online 1v1"],
                summary: "Poll room status and update player heartbeat",
                security: [{ bearerAuth: [] }],
                parameters: [
                    { name: "roomCode", in: "path", required: true, schema: { type: "string" } },
                    { name: "user", in: "query", required: false, schema: { type: "string" } }
                ],
                responses: {
                    200: { description: "Current room state" }
                }
            }
        },
        "/online/room/submitMoves": {
            post: {
                tags: ["Online 1v1"],
                summary: "Submit moves for the current round",
                security: [{ bearerAuth: [] }],
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/SubmitMovesRequest" } } }
                },
                responses: {
                    200: { description: "Submission confirmation and bothSubmitted flag" }
                }
            }
        },
        "/online/room/nextRound": {
            post: {
                tags: ["Online 1v1"],
                summary: "Advance room to the next round and sync HP",
                security: [{ bearerAuth: [] }],
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/NextRoundRequest" } } }
                },
                responses: {
                    200: { description: "Updated room state" }
                }
            }
        },
        "/online/room/finishMatch": {
            post: {
                tags: ["Online 1v1"],
                summary: "Mark 1v1 match as finished with winner",
                security: [{ bearerAuth: [] }],
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/FinishMatchRequest" } } }
                },
                responses: {
                    200: { description: "Match finished confirmation" }
                }
            }
        },
        "/online/room/rematch": {
            post: {
                tags: ["Online 1v1"],
                summary: "Request a rematch in the current room",
                security: [{ bearerAuth: [] }],
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/RoomActionRequest" } } }
                },
                responses: {
                    200: { description: "Updated room rematch state" }
                }
            }
        },
        "/online/room/leave": {
            post: {
                tags: ["Online 1v1"],
                summary: "Leave or close a 1v1 room",
                security: [{ bearerAuth: [] }],
                requestBody: {
                    required: true,
                    content: { "application/json": { schema: { $ref: "#/components/schemas/RoomActionRequest" } } }
                },
                responses: {
                    200: { description: "Leave confirmation" }
                }
            }
        },
        "/match/create": {
            post: {
                tags: ["Match"],
                summary: "Create a match record",
                requestBody: {
                    required: true,
                    content: {
                        "application/json": {
                            schema: {
                                type: "object",
                                properties: {
                                    p1: { type: "integer" },
                                    p2: { type: "integer" },
                                    map: { type: "integer" }
                                }
                            }
                        }
                    }
                },
                responses: { 200: { description: "Created matchID" } }
            }
        },
        "/match/winner": {
            post: {
                tags: ["Match"],
                summary: "Update winner for an existing match",
                requestBody: {
                    required: true,
                    content: {
                        "application/json": {
                            schema: {
                                type: "object",
                                properties: {
                                    matchID: { type: "integer" },
                                    winnerID: { type: "integer" }
                                }
                            }
                        }
                    }
                },
                responses: { 200: { description: "Update status" } }
            }
        },
        "/match/saveMatch": {
            post: {
                tags: ["Match"],
                summary: "Save a completed match and its round moves to MySQL",
                requestBody: {
                    required: true,
                    content: {
                        "application/json": {
                            schema: {
                                type: "object",
                                properties: {
                                    player1: { type: "string" },
                                    player2: { type: "string" },
                                    winner: { type: "string" },
                                    mapId: { type: "integer" },
                                    rounds: { type: "string", description: "JSON-encoded array of round data" }
                                }
                            }
                        }
                    }
                },
                responses: { 200: { description: "Save confirmation" } }
            }
        },
        "/stats/topPlayers": {
            get: {
                tags: ["Stats"],
                summary: "Get top players leaderboard",
                responses: { 200: { description: "Top players list" } }
            }
        },
        "/stats/matchHistory": {
            get: {
                tags: ["Stats"],
                summary: "Get recent match history",
                responses: { 200: { description: "Match history list" } }
            }
        },
        "/stats/mostPlayedMap": {
            get: {
                tags: ["Stats"],
                summary: "Get most played maps",
                responses: { 200: { description: "Map play count list" } }
            }
        },
        "/stats/playerStats/{username}": {
            get: {
                tags: ["Stats"],
                summary: "Get stats for a specific player",
                parameters: [{ name: "username", in: "path", required: true, schema: { type: "string" } }],
                responses: { 200: { description: "Player statistics" } }
            }
        },
        "/stats/winRate": {
            get: {
                tags: ["Stats"],
                summary: "Get win rate leaderboard",
                responses: { 200: { description: "Win rate list" } }
            }
        },
        "/stats/mostUsedMove/{username}": {
            get: {
                tags: ["Stats"],
                summary: "Get most used move for a specific player",
                parameters: [{ name: "username", in: "path", required: true, schema: { type: "string" } }],
                responses: { 200: { description: "Most used move stats" } }
            }
        },
        "/rules/rules": {
            get: {
                tags: ["Rules"],
                summary: "Get rules",
                responses: { 200: { description: "Rules object" } }
            }
        }
    }
};

module.exports = swaggerSpec;
