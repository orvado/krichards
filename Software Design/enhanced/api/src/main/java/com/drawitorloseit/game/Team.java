package com.drawitorloseit.game;

import jakarta.persistence.FetchType;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.ManyToOne;
import jakarta.persistence.Table;
import jakarta.persistence.UniqueConstraint;

/** A team belongs to one game; names are unique within that game. */
@jakarta.persistence.Entity
@Table(name = "teams", uniqueConstraints = {
        @UniqueConstraint(name = "uk_team_game_name", columnNames = {"game_id", "name"})
})
public class Team extends Entity {
    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "game_id", nullable = false)
    private Game game;

    protected Team() {
        super();
    }

    public Team(Game game, String name) {
        super(name);
        this.game = game;
    }

    public Game getGame() {
        return game;
    }
}
