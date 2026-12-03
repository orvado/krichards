package com.drawitorloseit.security;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.util.List;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.core.context.SecurityContextHolder;
import org.springframework.web.filter.OncePerRequestFilter;

/** Authenticates clients with a deployment-provided secret; never logs the key. */
public class ApiKeyFilter extends OncePerRequestFilter {
    private static final String HEADER = "X-API-Key";  // The HTTP header used to pass the API key
    private final byte[] expectedKey;

    public ApiKeyFilter(String apiKey) {
        if (apiKey.length() < 32) {
            throw new IllegalStateException("DRAWIT_API_KEY must contain at least 32 characters.");
        }
        expectedKey = apiKey.getBytes(StandardCharsets.UTF_8);
    }

    /** Filters incoming requests and authenticates them using the API key.
     * If the key is missing or invalid, responds with 401 Unauthorized.
     */
    @Override
    protected void doFilterInternal(
            HttpServletRequest request, HttpServletResponse response, FilterChain chain)
            throws ServletException, IOException {
        String supplied = request.getHeader(HEADER);
        // If the API key is missing or does not match the expected key, reject the request.
        if (supplied == null || !MessageDigest.isEqual(
                expectedKey, supplied.getBytes(StandardCharsets.UTF_8))) {
            response.setStatus(HttpServletResponse.SC_UNAUTHORIZED);
            response.setContentType("application/problem+json");
            response.setHeader("Cache-Control", "no-store");
            response.getWriter().write(
                    "{\"type\":\"about:blank\",\"title\":\"Unauthorized\",\"status\":401}");
            return;
        }

        // At this point, the API key has been validated successfully.
        var authentication = UsernamePasswordAuthenticationToken.authenticated(
                "api-client", null, List.of(new SimpleGrantedAuthority("ROLE_API_CLIENT")));
        SecurityContextHolder.getContext().setAuthentication(authentication);
        chain.doFilter(request, response);
    }
}
