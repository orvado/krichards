package com.drawitorloseit.api;

import com.drawitorloseit.api.dto.GameResponse;
import com.drawitorloseit.api.dto.NameRequest;
import com.drawitorloseit.api.dto.PlayerResponse;
import com.drawitorloseit.api.dto.TeamResponse;
import jakarta.validation.Valid;
import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Positive;
import jakarta.validation.constraints.Size;
import java.net.URI;
import org.springframework.http.ResponseEntity;
import org.springframework.validation.annotation.Validated;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RequestParam;
import org.springframework.web.bind.annotation.RestController;

/** HTTP resource operations for games and their nested teams and players. */
@RestController
@RequestMapping("/api/games")
@Validated
public class GameController {
    private final GameService games;  // Service for handling game-related operations

    /** Constructs a GameController with the specified GameService.
     * @param games The GameService to be used by this controller
     */
    public GameController(GameService games) {
        this.games = games;
    }

    /** Creates a new game with the specified name.
     * @param request The request containing the name of the game
     * @return The response entity containing the created game
     */
    @PostMapping
    public ResponseEntity<GameResponse> createGame(@Valid @RequestBody NameRequest request) {
        GameResponse game = games.createGame(request.name());
        return ResponseEntity.created(location("/api/games/" + game.id())).body(game);
    }

    /** Retrieves a game by its ID.
     * @param gameId The ID of the game
     * @return The response representing the retrieved game
     */
    @GetMapping("/{gameId}")
    public GameResponse getGame(@PathVariable @Positive long gameId) {
        return games.getGame(gameId);
    }

    /** Adds a new team to the specified game.
     * @param gameId The ID of the game
     * @param request The request containing the name of the team
     * @return The response entity containing the created team
     */
    @PostMapping("/{gameId}/teams")
    public ResponseEntity<TeamResponse> addTeam(
            @PathVariable @Positive long gameId, @Valid @RequestBody NameRequest request) {
        GameService.Created<TeamResponse> result = games.addTeam(gameId, request.name());
        if (!result.created()) {
            return ResponseEntity.ok(result.value());
        }
        return ResponseEntity.created(location(
                "/api/games/" + gameId + "/teams/" + result.value().id())).body(result.value());
    }

    /** Retrieves a team by its name within the specified game.
     * @param gameId The ID of the game
     * @param name The name of the team
     * @return The response representing the retrieved team
     */
    @GetMapping("/{gameId}/teams")
    public TeamResponse getTeamByName(
            @PathVariable @Positive long gameId,
            @RequestParam @NotBlank @Size(max = 100) String name) {
        return games.getTeamByName(gameId, name);
    }

    /** Retrieves a team by its ID within the specified game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @return The response representing the retrieved team
     */
    @GetMapping("/{gameId}/teams/{teamId}")
    public TeamResponse getTeam(
            @PathVariable @Positive long gameId, @PathVariable @Positive long teamId) {
        return games.getTeam(gameId, teamId);
    }

    /** Adds a new player to the specified team within the specified game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @param request The request containing the name of the player
     * @return The response entity containing the created player
     */
    @PostMapping("/{gameId}/teams/{teamId}/players")
    public ResponseEntity<PlayerResponse> addPlayer(
            @PathVariable @Positive long gameId,
            @PathVariable @Positive long teamId,
            @Valid @RequestBody NameRequest request) {
        GameService.Created<PlayerResponse> result =
                games.addPlayer(gameId, teamId, request.name());
        if (!result.created()) {
            return ResponseEntity.ok(result.value());
        }
        return ResponseEntity.created(location("/api/games/" + gameId + "/teams/" + teamId
                + "/players/" + result.value().id())).body(result.value());
    }

    /** Retrieves a player by its name within the specified team and game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @param name The name of the player
     * @return The response representing the retrieved player
     */
    @GetMapping("/{gameId}/teams/{teamId}/players")
    public PlayerResponse getPlayerByName(
            @PathVariable @Positive long gameId,
            @PathVariable @Positive long teamId,
            @RequestParam @NotBlank @Size(max = 100) String name) {
        return games.getPlayerByName(gameId, teamId, name);
    }

    /** Retrieves a player by its ID within the specified team and game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @param playerId The ID of the player
     * @return The response representing the retrieved player
     */
    @GetMapping("/{gameId}/teams/{teamId}/players/{playerId}")
    public PlayerResponse getPlayer(
            @PathVariable @Positive long gameId,
            @PathVariable @Positive long teamId,
            @PathVariable @Positive long playerId) {
        return games.getPlayer(gameId, teamId, playerId);
    }

    /** Relative locations avoid reflecting an untrusted Host header into responses. */
    private static URI location(String path) {
        return URI.create(path);
    }
}
