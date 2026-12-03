package com.drawitorloseit.api.dto;

import com.drawitorloseit.game.Team;

public record TeamResponse(Long id, String name, Long gameId) {
    public static TeamResponse from(Team team) {
        return new TeamResponse(team.getId(), team.getName(), team.getGame().getId());
    }
}
