package com.drawitorloseit.security;

import jakarta.servlet.FilterChain;
import jakarta.servlet.ReadListener;
import jakarta.servlet.ServletException;
import jakarta.servlet.ServletInputStream;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletRequestWrapper;
import jakarta.servlet.http.HttpServletResponse;
import java.io.BufferedReader;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStreamReader;
import java.nio.charset.Charset;
import java.nio.charset.StandardCharsets;
import org.springframework.core.Ordered;
import org.springframework.core.annotation.Order;
import org.springframework.stereotype.Component;
import org.springframework.web.filter.OncePerRequestFilter;

/** Caps JSON request buffering so oversized or chunked bodies cannot exhaust memory. */
@Component
@Order(Ordered.LOWEST_PRECEDENCE)
public class PayloadLimitFilter extends OncePerRequestFilter {
    private static final int MAX_BYTES = 16 * 1024;  // Maximum allowed request body size in bytes

    /** Filters incoming requests and rejects those with payloads exceeding the maximum allowed size.
     * Responds with 413 Payload Too Large if the request body is too large.
     */
    @Override
    protected void doFilterInternal(
            HttpServletRequest request, HttpServletResponse response, FilterChain chain)
            throws ServletException, IOException {
        if (request.getContentLengthLong() > MAX_BYTES) {
            reject(response);
            return;
        }

        byte[] body = request.getInputStream().readNBytes(MAX_BYTES + 1);
        if (body.length > MAX_BYTES) {
            reject(response);
            return;
        }
        chain.doFilter(new BufferedBodyRequest(request, body), response);
    }

    /** Sends a 413 Payload Too Large response to the client. */
    private static void reject(HttpServletResponse response) throws IOException {
        response.setStatus(HttpServletResponse.SC_REQUEST_ENTITY_TOO_LARGE);
        response.setContentType("application/problem+json");
        response.setHeader("Cache-Control", "no-store");
        response.getWriter().write(
                "{\"type\":\"about:blank\",\"title\":\"Payload Too Large\",\"status\":413}");
    }

    /** Wraps an HttpServletRequest and buffers its body for repeated reads.
     * This allows the request body to be read multiple times without exhausting memory.
     */
    private static final class BufferedBodyRequest extends HttpServletRequestWrapper {
        private final byte[] body;
        private final ServletInputStream input;

        private BufferedBodyRequest(HttpServletRequest request, byte[] body) {
            super(request);
            this.body = body;
            ByteArrayInputStream stream = new ByteArrayInputStream(body);
            input = new ServletInputStream() {
                @Override
                public int read() {
                    return stream.read();
                }

                @Override
                public boolean isFinished() {
                    return stream.available() == 0;
                }

                @Override
                public boolean isReady() {
                    return true;
                }

                @Override
                public void setReadListener(ReadListener listener) {
                    throw new UnsupportedOperationException("Async body reads are not supported.");
                }
            };
        }

        /** Returns the length of the buffered request body. */
        @Override
        public int getContentLength() {
            return body.length;
        }

        /** Returns the length of the buffered request body as a long. */
        @Override
        public long getContentLengthLong() {
            return body.length;
        }

        /** Returns a ServletInputStream for reading the buffered request body. */
        @Override
        public ServletInputStream getInputStream() {
            return input;
        }

        /** Returns a BufferedReader for reading the buffered request body. */
        @Override
        public BufferedReader getReader() throws IOException {
            String encoding = getCharacterEncoding();
            Charset charset = encoding == null ? StandardCharsets.UTF_8 : Charset.forName(encoding);
            return new BufferedReader(new InputStreamReader(input, charset));
        }
    }
}
