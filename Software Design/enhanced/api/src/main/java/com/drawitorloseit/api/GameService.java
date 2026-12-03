package com.drawitorloseit.api;

import com.drawitorloseit.api.dto.GameResponse;
import com.drawitorloseit.api.dto.PlayerResponse;
import com.drawitorloseit.api.dto.TeamResponse;
import com.drawitorloseit.game.Game;
import com.drawitorloseit.game.GameRepository;
import com.drawitorloseit.game.Player;
import com.drawitorloseit.game.PlayerRepository;
import com.drawitorloseit.game.Team;
import com.drawitorloseit.game.TeamRepository;
import jakarta.persistence.EntityNotFoundException;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

/** Implements the game hierarchy rules behind the HTTP controllers. */
@Service
public class GameService {
    private final GameRepository games;  // Repository for managing Game entities
    private final TeamRepository teams;  // Repository for managing Team entities
    private final PlayerRepository players;  // Repository for managing Player entities

    /** Constructs the service with the required repositories.
     * @param games Repository for managing Game entities
     * @param teams Repository for managing Team entities
     * @param players Repository for managing Player entities
     */
    public GameService(GameRepository games, TeamRepository teams, PlayerRepository players) {
        this.games = games;
        this.teams = teams;
        this.players = players;
    }
    /** Creates a new game with the given name.
     * @param name The name of the game
     * @return The response representing the created game
     */
    @Transactional
    public GameResponse createGame(String name) {
        return GameResponse.from(games.save(new Game(normalize(name))));
    }

    /** Retrieves a game by its ID.
     * @param gameId The ID of the game
     * @return The response representing the retrieved game
     */
    @Transactional(readOnly = true)
    public GameResponse getGame(long gameId) {
        return GameResponse.from(games.findById(gameId)
                .orElseThrow(() -> missing("Game")));
    }

    /** Adds a new team to the specified game.
     * @param gameId The ID of the game
     * @param name The name of the team
     * @return The response representing the created team
     */
    @Transactional
    public Created<TeamResponse> addTeam(long gameId, String name) {
        Game game = games.findByIdForUpdate(gameId)
                .orElseThrow(() -> missing("Game"));
        String normalizedName = normalize(name);
        return teams.findByGame_IdAndName(gameId, normalizedName)
                .map(team -> new Created<>(TeamResponse.from(team), false))
                .orElseGet(() -> new Created<>(
                        TeamResponse.from(teams.save(new Team(game, normalizedName))), true));
    }

    /** Retrieves a team by its ID within the specified game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @return The response representing the retrieved team
     */
    @Transactional(readOnly = true)
    public TeamResponse getTeam(long gameId, long teamId) {
        return TeamResponse.from(teams.findByGame_IdAndId(gameId, teamId)
                .orElseThrow(() -> missing("Team")));
    }

    /** Retrieves a team by its name within the specified game.
     * @param gameId The ID of the game
     * @param name The name of the team
     * @return The response representing the retrieved team
     */
    @Transactional(readOnly = true)
    public TeamResponse getTeamByName(long gameId, String name) {
        return TeamResponse.from(teams.findByGame_IdAndName(gameId, normalize(name))
                .orElseThrow(() -> missing("Team")));
    }

    /** Adds a new player to the specified team within the specified game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @param name The name of the player
     * @return The response representing the created player
     */
    @Transactional
    public Created<PlayerResponse> addPlayer(long gameId, long teamId, String name) {
        Team team = teams.findByIdAndGameForUpdate(gameId, teamId)
                .orElseThrow(() -> missing("Team"));
        String normalizedName = normalize(name);
        return players.findByTeam_IdAndName(teamId, normalizedName)
                .map(player -> new Created<>(PlayerResponse.from(player), false))
                .orElseGet(() -> new Created<>(
                        PlayerResponse.from(players.save(new Player(team, normalizedName))), true));
    }

    /** Retrieves a player by its ID within the specified team and game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @param playerId The ID of the player
     * @return The response representing the retrieved player
     */
    @Transactional(readOnly = true)
    public PlayerResponse getPlayer(long gameId, long teamId, long playerId) {
        requireTeam(gameId, teamId);
        return PlayerResponse.from(players.findByTeam_IdAndId(teamId, playerId)
                .orElseThrow(() -> missing("Player")));
    }

    /** Retrieves a player by its name within the specified team and game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @param name The name of the player
     * @return The response representing the retrieved player
     */
    @Transactional(readOnly = true)
    public PlayerResponse getPlayerByName(long gameId, long teamId, String name) {
        requireTeam(gameId, teamId);
        return PlayerResponse.from(players.findByTeam_IdAndName(teamId, normalize(name))
                .orElseThrow(() -> missing("Player")));
    }

    /** Ensures that the specified team exists within the specified game.
     * @param gameId The ID of the game
     * @param teamId The ID of the team
     * @throws EntityNotFoundException if the team does not exist
     */
    private void requireTeam(long gameId, long teamId) {
        if (!teams.existsByGame_IdAndId(gameId, teamId)) {
            throw missing("Team");
        }
    }

    /** Normalizes a name by trimming leading and trailing whitespace.
     * @param name The name to normalize
     * @return The normalized name
     */
    private static String normalize(String name) {
        return name.trim();
    }

    /** Creates an EntityNotFoundException for the specified entity.
     * @param entity The name of the entity that was not found
     * @return The EntityNotFoundException
     */
    private static EntityNotFoundException missing(String entity) {
        return new EntityNotFoundException(entity + " not found.");
    }

    /** Represents the result of a creation operation.
     * @param <T> The type of the created entity
     * @param value The created entity
     * @param created Whether the entity was newly created
     */
    public record Created<T>(T value, boolean created) {
    }
}
