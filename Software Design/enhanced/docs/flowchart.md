# Draw It or Lose It — Pre-Implementation Flowchart

This flowchart covers the first useful game-management workflow described in
`Software Design.docx`: create a game, add teams, add players, and look up
entities. User registration and authentication are shown as an entry boundary;
their detailed flows are not specified in the design document.

```mermaid
flowchart TD
    A([Client opens application]) --> B{Authenticated?}
    B -- No --> C[Register or sign in]
    C --> D[Web application sends HTTPS request to Web API]
    B -- Yes --> D

    D --> E{Requested operation}
    E -- Create game --> F[Validate game name and request]
    F --> G[Persist game and generate unique ID]
    G --> H[Return game]

    E -- Add team --> I[Find game by ID]
    I --> J{Game exists?}
    J -- No --> X[Return not found]
    J -- Yes --> K[Check team name within this game]
    K --> L{Team name already exists?}
    L -- Yes --> M[Return existing team; do not create duplicate]
    L -- No --> N[Atomically enforce uniqueness; generate ID and persist]
    N --> O[Return team]

    E -- Add player --> P[Find team within its game]
    P --> Q{Team exists?}
    Q -- No --> X
    Q -- Yes --> R[Check player name within this team]
    R --> S{Player name already exists?}
    S -- Yes --> T[Return existing player; do not create duplicate]
    S -- No --> U[Atomically enforce uniqueness; generate ID and persist]
    U --> V[Return player]

    E -- Look up --> W[Find game by ID, team by ID or name in game, or player by ID or name in team]
    W --> Y{Entity exists?}
    Y -- Yes --> Z[Return entity]
    Y -- No --> X

    H --> AA([Client displays result])
    M --> AA
    O --> AA
    T --> AA
    V --> AA
    Z --> AA
    X --> AB[Return a clear not-found error]
    AB --> AA
```

## Flow notes

- Team-name uniqueness is scoped to one game; player-name uniqueness is scoped
  to one team. The document does not establish whether comparisons are
  case-sensitive or whether names are trimmed/normalized.
- Duplicate additions return the existing entity without creating another
  record, as specified. The API response should make it possible for a client
  to distinguish an existing entity from a newly created one.
- IDs must remain unique across API replicas. A singleton in one process cannot
  guarantee that property once multiple API instances are deployed; use
  database-generated IDs or a distributed-safe ID strategy.
- Database reads and writes should be atomic where uniqueness is enforced, so
  simultaneous requests cannot create duplicate names.
- Registration, sign-in, authorization policy, and error response formats need
  detailed requirements before implementation.
