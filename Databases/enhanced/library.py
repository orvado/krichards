"""Library lending system (PostgreSQL) with simple member authentication.
@author: Ken Richards (kenneth.richards4@snhu.edu)
@date: 2026-11-05

Requires: pip install psycopg2-binary
"""
import hashlib
import hmac
import os

import psycopg2

SCHEMA = """
CREATE TABLE IF NOT EXISTS books (
    book_id          SERIAL PRIMARY KEY,
    title            VARCHAR(100) NOT NULL,
    author           VARCHAR(100),
    genre            VARCHAR(50),
    available_copies INT NOT NULL CHECK (available_copies >= 0)
);

CREATE TABLE IF NOT EXISTS members (
    member_id     SERIAL PRIMARY KEY,
    name          VARCHAR(100) NOT NULL,
    email         VARCHAR(100) NOT NULL UNIQUE,
    password_hash BYTEA NOT NULL,          -- salt + scrypt hash, never plain text
    join_date     DATE NOT NULL DEFAULT CURRENT_DATE
);

CREATE TABLE IF NOT EXISTS lending (
    lending_id  SERIAL PRIMARY KEY,
    book_id     INT NOT NULL REFERENCES books(book_id),
    member_id   INT NOT NULL REFERENCES members(member_id),
    borrow_date DATE NOT NULL DEFAULT CURRENT_DATE,
    return_date DATE                       -- NULL while the book is still out
);
"""


def hash_password(password: str, salt: bytes = None) -> bytes:
    """Return salt (16 bytes) + scrypt hash; a fresh random salt is used per user."""
    salt = salt or os.urandom(16)
    return salt + hashlib.scrypt(password.encode(), salt=salt, n=2**14, r=8, p=1)


def verify_password(password: str, stored: bytes) -> bool:
    """Re-hash with the stored salt and compare in constant time."""
    stored = bytes(stored)  # psycopg2 returns BYTEA as memoryview
    return hmac.compare_digest(hash_password(password, stored[:16]), stored)


class Library:
    def __init__(self, dsn: str):
        """dsn example: 'dbname=library user=postgres password=secret host=localhost'"""
        self.conn = psycopg2.connect(dsn)

    def setup_database(self):
        """Create the tables if they do not exist."""
        with self.conn, self.conn.cursor() as cur:  # 'with conn' commits or rolls back
            cur.execute(SCHEMA)

    def add_book(self, title, author, genre, copies):
        with self.conn, self.conn.cursor() as cur:
            cur.execute(
                "INSERT INTO books (title, author, genre, available_copies) "
                "VALUES (%s, %s, %s, %s) RETURNING book_id",
                (title, author, genre, copies),
            )
            return cur.fetchone()[0]

    def list_books(self):
        """Return the catalog and the number of copies currently available."""
        with self.conn, self.conn.cursor() as cur:
            cur.execute(
                "SELECT book_id, title, author, genre, available_copies "
                "FROM books ORDER BY title, book_id"
            )
            return cur.fetchall()

    def list_loans(self, email, password):
        """Return a member's open loans, or None if authentication fails."""
        member_id = self.login(email, password)
        if member_id is None:
            return None
        with self.conn, self.conn.cursor() as cur:
            cur.execute(
                "SELECT lending.lending_id, books.title, lending.borrow_date "
                "FROM lending JOIN books ON lending.book_id = books.book_id "
                "WHERE lending.member_id = %s AND lending.return_date IS NULL "
                "ORDER BY lending.borrow_date, lending.lending_id",
                (member_id,),
            )
            return cur.fetchall()

    # ---- Authentication ----
    def register(self, name, email, password):
        """Create a member account; returns member_id, or None if email is taken."""
        if not name or "@" not in email or len(password) < 8:
            raise ValueError("Need a name, a valid email, and a password of 8+ characters")
        try:
            with self.conn, self.conn.cursor() as cur:
                cur.execute(
                    "INSERT INTO members (name, email, password_hash) "
                    "VALUES (%s, %s, %s) RETURNING member_id",
                    (name, email.lower(), hash_password(password)),
                )
                return cur.fetchone()[0]
        except psycopg2.errors.UniqueViolation:
            return None

    def login(self, email, password):
        """Return member_id if credentials are valid, otherwise None."""
        with self.conn, self.conn.cursor() as cur:
            cur.execute("SELECT member_id, password_hash FROM members WHERE email = %s",
                        (email.lower(),))
            row = cur.fetchone()
        return row[0] if row and verify_password(password, row[1]) else None

    # ---- Lending (each call re-authenticates the member) ----
    def check_out(self, email, password, book_id):
        """Borrow a book. Returns lending_id, or None if auth fails/no copies left."""
        member_id = self.login(email, password)
        if member_id is None:
            return None
        with self.conn, self.conn.cursor() as cur:
            # Check if the book has available copies and insert a lending record.
            cur.execute(
                "SELECT available_copies FROM books WHERE book_id = %s FOR UPDATE",
                (book_id,)
            )
            row = cur.fetchone()
            if not row or row[0] <= 0:
                return None
            # Insert the lending record and decrement the available copies.
            cur.execute(
                "INSERT INTO lending (book_id, member_id) VALUES (%s, %s) RETURNING lending_id",
                (book_id, member_id)
            )
            lending_id = cur.fetchone()[0]
            cur.execute(
                "UPDATE books SET available_copies = available_copies - 1 WHERE book_id = %s",
                (book_id,)
            )
            return lending_id

    def return_book(self, email, password, lending_id):
        """Return a book the member borrowed. Returns True on success."""
        member_id = self.login(email, password)
        if member_id is None:
            return False
        with self.conn, self.conn.cursor() as cur:
            # Only the borrowing member can return it, and only once
            cur.execute("UPDATE lending SET return_date = CURRENT_DATE "
                        "WHERE lending_id = %s AND member_id = %s AND return_date IS NULL "
                        "RETURNING book_id", (lending_id, member_id))
            row = cur.fetchone()
            if row is None:
                return False
            cur.execute("UPDATE books SET available_copies = available_copies + 1 "
                        "WHERE book_id = %s", (row[0],))
            return True

    def close(self):
        self.conn.close()


# Main entry point for the script
if __name__ == "__main__":
    # Example usage of the Library class
    lib = Library("dbname=library user=postgres password=secret host=localhost")
    lib.setup_database()
    book = lib.add_book("Dune", "Frank Herbert", "Sci-Fi", 2)
    lib.register("Ann", "ann@example.com", "correct horse")
    loan = lib.check_out("ann@example.com", "correct horse", book)
    print("Checked out:", loan)
    print("Bad password:", lib.check_out("ann@example.com", "wrong", book))
    print("Returned:", lib.return_book("ann@example.com", "correct horse", loan))
    lib.close()
