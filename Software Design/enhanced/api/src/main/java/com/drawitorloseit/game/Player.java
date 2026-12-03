package com.drawitorloseit.game;

import jakarta.persistence.FetchType;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.ManyToOne;
import jakarta.persistence.Table;
import jakarta.persistence.UniqueConstraint;

/** A player belongs to one team; names are unique within that team. */
@jakarta.persistence.Entity
@Table(name = "players", uniqueConstraints = {
        @UniqueConstraint(name = "uk_player_team_name", columnNames = {"team_id", "name"})
})
public class Player extends Entity {
    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "team_id", nullable = false)
    private Team team;

    protected Player() {
        super();
    }

    public Player(Team team, String name) {
        super(name);
        this.team = team;
    }

    public Team getTeam() {
        return team;
    }
}
