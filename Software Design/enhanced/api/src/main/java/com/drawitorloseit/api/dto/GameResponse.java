package com.drawitorloseit.api.dto;

import com.drawitorloseit.game.Game;

public record GameResponse(Long id, String name) {
    public static GameResponse from(Game game) {
        return new GameResponse(game.getId(), game.getName());
    }
}
