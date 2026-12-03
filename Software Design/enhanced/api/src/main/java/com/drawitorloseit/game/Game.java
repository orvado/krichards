package com.drawitorloseit.game;

import jakarta.persistence.Table;

/** A game record; related teams are queried only when requested. */
@jakarta.persistence.Entity
@Table(name = "games")
public class Game extends Entity {
    protected Game() {
        super();
    }

    public Game(String name) {
        super(name);
    }
}
