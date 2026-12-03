# Library lending

The local web interface uses Django for form validation, HTML escaping, and CSRF protection. It uses the existing PostgreSQL library rather than a separate database. Members enter their credentials for each lending action; no password is kept in a session. Book management remains outside the web interface.

## Run locally (PowerShell)

1. Create a PostgreSQL database and user, and make sure the user can create tables in that database.
2. Install dependencies: `python -m pip install -r requirements.txt`
3. Configure the connection for this terminal, replacing the placeholders:
   ```powershell
   $env:LIBRARY_DATABASE_URL = "dbname=library user=library_user password=YOUR_PASSWORD host=localhost"
   ```
   Do not commit credentials. For other PostgreSQL connection options, see the psycopg2 connection documentation.
4. Create the tables once:
   ```powershell
   python -c "import os; from library import Library; lib = Library(os.environ['LIBRARY_DATABASE_URL']); lib.setup_database(); lib.close()"
   ```
5. Add books through `Library.add_book(...)` or PostgreSQL, then start the site:
   ```powershell
   python webapp.py runserver 127.0.0.1:8000
   ```
   Open `http://127.0.0.1:8000/`. Enter a book ID to borrow it; use **View my loans** to find a loan ID for returning it.

This is a local coursework application, not a production deployment. The development server uses HTTP, has no rate limiting, and creates a new signing key on each restart. Do not expose it to the internet or use real passwords. A public deployment needs HTTPS, persistent secret management, appropriate authentication and rate limiting, and a production server.

Run the web tests with `python -m unittest discover -s tests`.
