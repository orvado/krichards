# Draw It or Lose It API

This web service uses a Spring Boot REST API for managing games, teams, and players.
The API uses a local H2 file database by default. Records will survive restarts.

## Run locally

Requires Java 21 or later and Maven. Set a random API key of at least 32
characters in the same terminal before starting the service:

```powershell
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$env:DRAWIT_API_KEY = [Convert]::ToBase64String($bytes)
$rng.Dispose()
mvn spring-boot:run
```

By default, the database is `api/data/drawitorloseit.mv.db` when run from the
`api` directory. Set `DRAWIT_DB_PATH` to change the database file path. Keep
the API key out of source control and logs.

All routes require the `X-API-Key` header. Requests and responses use JSON.
Names are trimmed, required, limited to 100 characters, and compared
case-sensitively.

## Endpoints

| Method | Path | Purpose |
|---|---|---|
| `POST` | `/api/games` | Create a game |
| `GET` | `/api/games/{gameId}` | Find a game by ID |
| `POST` | `/api/games/{gameId}/teams` | Add a team; return existing team for duplicate name |
| `GET` | `/api/games/{gameId}/teams/{teamId}` | Find a team by ID |
| `GET` | `/api/games/{gameId}/teams?name={name}` | Find a team by name |
| `POST` | `/api/games/{gameId}/teams/{teamId}/players` | Add a player; return existing player for duplicate name |
| `GET` | `/api/games/{gameId}/teams/{teamId}/players/{playerId}` | Find a player by ID |
| `GET` | `/api/games/{gameId}/teams/{teamId}/players?name={name}` | Find a player by name |

New records return `201 Created` and a relative `Location` header. Duplicate
team/player additions return `200 OK`. Missing resources return `404`; invalid
requests return `400`; missing or invalid keys return `401`; request bodies
larger than 16 KiB return `413`.

## Security and deployment

The API key is a shared service credential, not user authentication or
authorization. The key must be at least 32 characters and is compared without
logging its value. No browser CORS origins are enabled. Do not expose this
service over public plaintext HTTP: use a TLS-terminating reverse proxy and
replace local H2 storage with a managed production database before deployment.
The server binds to localhost by default; set `SERVER_ADDRESS=0.0.0.0` only
when a trusted TLS-terminating proxy requires network access. The local H2
database is not encrypted at rest.
For public deployments, also add per-user authentication, rate limiting, a
managed database, and versioned schema migrations at the appropriate layers.
