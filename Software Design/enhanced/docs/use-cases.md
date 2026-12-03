# Draw It or Lose It — Use Cases

## Purpose and scope

These use cases describe the game-management capabilities exposed through the
RESTful API for a website or other clients.

## Actors

- **API client:** A website or other client that sends authenticated requests
  and presents results to a user.
- **Game service:** The application logic and persistent store that manage
  games, teams, and players.

The API currently uses one shared API key for service-to-service access. It
does not identify individual users or implement user-level permissions.

## Use cases

### UC-1: Create a game

- **Actor:** API client
- **Condition:** The client has a game name and a valid API key.
- **Process flow:** The client submits a create-game request. The service validates
  the request, assigns a persistent ID, creates the game, and returns the game
  data with `201 Created` and a `Location` header.
- **Alternative:** If the request is invalid, the API returns a clear
  validation error.
- **Desired Result:** A game is available for team management.

### UC-2: Find a game

- **Actor:** API client
- **Condition:** The client has a game ID and a valid API key.
- **Process flow:** The client requests the game by ID. The service returns the
  matching game.
- **Alternative:** If no game has that ID, the API returns a not-found response.

### UC-3: Add a team to a game

- **Actor:** API client
- **Condition:** The client has a game ID, team name, and valid API key.
- **Process flow:** The service verifies the game, adds the team, assigns an ID,
  and returns the team data.
- **Alternative:** If the game does not exist, return not found. If a team with
  that name already exists in the game, return the existing team with `200 OK`
  without creating a duplicate. A new team returns `201 Created`.
- **Desired Result:** The team belongs to the specified game.

### UC-4: Find a team

- **Actor:** API client
- **Condition:** The client has a game ID, either a team ID or team name, and a
  valid API key.
- **Process flow:** The service searches for the team within that game and returns
  it if found.
- **Alternative:** If no matching team exists in the game, return not found.

### UC-5: Add a player to a team

- **Actor:** API client
- **Condition:** The client has a game ID, team ID, player name, and valid API
  key.
- **Process flow:** The service verifies the team, adds the player, assigns an ID,
  and returns the player data.
- **Alternative:** If the team does not exist, return not found. If a player
  with that name already exists in the team, return the existing player with
  `200 OK` without creating a duplicate. A new player returns `201 Created`.
- **Desired Result:** The player belongs to the specified team.

### UC-6: Find a player

- **Actor:** API client
- **Condition:** The client has a game ID, team ID, either a player ID or
  player name, and a valid API key.
- **Process flow:** The service searches for the player within that team and
  returns the player if found.
- **Alternative:** If no matching player exists in the team, return not found.

## Rules and open decisions

- Team names are unique within a game; player names are unique within a team.
  Database constraints enforce these rules, and parent-row locks serialize
  concurrent additions.
- Names are trimmed, required, limited to 100 characters, and compared
  case-sensitively.
- Invalid requests return `400`; missing resources return `404`; missing or
  invalid API keys return `401`; unexpected failures do not expose internal
  details.
- Data is stored in a local H2 file database by default. Configure a production
  database and TLS termination before exposing the service publicly.
- The API key is shared by clients; user registration, per-user permissions,
  key rotation, and production database operations are future work.
