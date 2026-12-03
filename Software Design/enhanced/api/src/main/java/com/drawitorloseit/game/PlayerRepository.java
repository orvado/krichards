package com.drawitorloseit.game;

import java.util.Optional;
import org.springframework.data.jpa.repository.JpaRepository;

public interface PlayerRepository extends JpaRepository<Player, Long> {
    Optional<Player> findByTeam_IdAndId(Long teamId, Long id);

    Optional<Player> findByTeam_IdAndName(Long teamId, String name);
}
