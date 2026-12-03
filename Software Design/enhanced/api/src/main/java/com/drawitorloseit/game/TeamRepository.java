package com.drawitorloseit.game;

import java.util.Optional;
import jakarta.persistence.LockModeType;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Lock;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

public interface TeamRepository extends JpaRepository<Team, Long> {
    boolean existsByGame_IdAndId(Long gameId, Long id);

    Optional<Team> findByGame_IdAndId(Long gameId, Long id);

    Optional<Team> findByGame_IdAndName(Long gameId, String name);

    /** Serialize player creation for a team across concurrent API requests. */
    @Lock(LockModeType.PESSIMISTIC_WRITE)
    @Query("select team from Team team where team.id = :id and team.game.id = :gameId")
    Optional<Team> findByIdAndGameForUpdate(@Param("gameId") Long gameId, @Param("id") Long id);
}
