package com.drawitorloseit.api.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Size;

/** Limits input to the only user-controlled field currently accepted. */
public record NameRequest(@NotBlank @Size(max = 100) String name) {
    public NameRequest {
        if (name != null) {
            name = name.trim();
        }
    }
}
