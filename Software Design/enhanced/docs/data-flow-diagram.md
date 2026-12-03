# Draw It or Lose It — Data Flow Diagram

## Scope

This diagram shows the implemented game/team/player REST API. A website or
another client sends an API key and a JSON request; the API validates the
request, applies game rules, and accesses persistent storage.

## Level 1 data flow

```mermaid
flowchart LR
    Website[Website client]
    Other[Other API client]
    API[REST API<br/>authenticate and validate]
    Logic[Game service<br/>validate and manage games, teams, players]
    Store[(H2 file database)]

    Website -->|Request + X-API-Key; HTTPS via trusted TLS proxy in production| API
    Other -->|Request + X-API-Key; HTTPS via trusted TLS proxy in production| API
    API -->|Authorized, validated command or query| Logic
    Logic -->|Read or write game, team, and player data| Store
    Store -->|Matching data or write result| Logic
    Logic -->|Entity data or not-found / validation result| API
    API -->|HTTP response: JSON data or error| Website
    API -->|HTTP response: JSON data or error| Other
```

## Data handled

- **Game:** ID and name for Draw It or Lose It game.
- **Team:** ID and name, associated with a game.
- **Player:** ID and name, associated with a team.
- **Request/response:** Client operation and identifying/name fields; the API
  returns an entity or a clear error result.

The database stores each entity separately, with foreign keys from team to game
and player to team. Unique constraints enforce team-name uniqueness per game
and player-name uniqueness per team. The local default is H2 file storage; use
a managed database for production.

The API key is shared between clients and does not provide user-level
authorization. Terminate TLS at a trusted reverse proxy before exposing the
service beyond a trusted local network. See the API setup and endpoint
guide.
