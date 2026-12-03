package com.drawitorloseit.api.dto;

import com.drawitorloseit.game.Player;

public record PlayerResponse(Long id, String name, Long teamId) {
    public static PlayerResponse from(Player player) {
        return new PlayerResponse(player.getId(), player.getName(), player.getTeam().getId());
    }
}
