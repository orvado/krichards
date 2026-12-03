package com.drawitorloseit;

import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import org.springframework.boot.SpringApplication;
import org.springframework.boot.security.autoconfigure.UserDetailsServiceAutoConfiguration;
import org.springframework.boot.autoconfigure.SpringBootApplication;

/** Starts the REST API after ensuring its local database directory exists. */
@SpringBootApplication(exclude = UserDetailsServiceAutoConfiguration.class)
public class DrawItOrLoseItApplication {
    public static void main(String[] args) throws IOException {
        // Ensures the local database directory exists before starting the application.
        Path databasePath = Path.of(
                System.getenv().getOrDefault("DRAWIT_DB_PATH", "./data/drawitorloseit"));
        Files.createDirectories(databasePath.toAbsolutePath().getParent());
        System.out.println("Database directory ensured at: " + databasePath.toAbsolutePath().getParent());
        System.out.println("Starting the application...");
        
        // Starts the Spring Boot application.
        SpringApplication.run(DrawItOrLoseItApplication.class, args);
    }
}
