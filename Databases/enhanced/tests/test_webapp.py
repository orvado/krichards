import unittest
from contextlib import contextmanager
from unittest.mock import MagicMock, patch

import psycopg2

import webapp
from django.test import Client


class WebAppTests(unittest.TestCase):
    def setUp(self):
        self.library = MagicMock()
        self.library.list_books.return_value = [(1, "<script>alert(1)</script>", "Author", None, 2)]

        @contextmanager
        def fake_library():
            yield self.library

        self.patch = patch("webapp.open_library", fake_library)
        self.patch.start()
        self.addCleanup(self.patch.stop)
        self.client = Client(enforce_csrf_checks=True, HTTP_HOST="localhost")

    def post(self, url, data):
        self.client.get("/")
        data["csrfmiddlewaretoken"] = self.client.cookies["csrftoken"].value
        return self.client.post(url, data)

    def test_catalog_escapes_html_and_sets_security_headers(self):
        response = self.client.get("/")
        self.assertEqual(response.status_code, 200)
        self.assertContainsText(response, "&lt;script&gt;alert(1)&lt;/script&gt;")
        self.assertNotContainsText(response, "<script>alert(1)</script>")
        self.assertIn("no-store", response.headers["Cache-Control"])
        self.assertEqual(response.headers["X-Frame-Options"], "DENY")
        self.assertTrue(response.cookies["csrftoken"]["httponly"])

    def assertContainsText(self, response, text):
        self.assertIn(text, response.content.decode())

    def assertNotContainsText(self, response, text):
        self.assertNotIn(text, response.content.decode())

    def test_csrf_and_post_only(self):
        self.assertEqual(self.client.post("/checkout/", {}).status_code, 403)
        self.assertEqual(self.client.get("/checkout/").status_code, 405)

    def test_register_validation_and_duplicate(self):
        invalid = self.post("/register/", {
            "register-name": "Ann", "register-email": "ann@example.com",
            "register-password": "short",
        })
        self.assertEqual(invalid.status_code, 400)
        self.library.register.assert_not_called()
        self.assertNotContainsText(invalid, 'value="short"')
        self.library.register.return_value = None
        response = self.post("/register/", {
            "register-name": "Ann", "register-email": "ann@example.com",
            "register-password": "long enough",
        })
        self.assertEqual(response.status_code, 302)
        self.assertContainsText(self.client.get("/"), "Email is already registered.")
        self.library.register.assert_called_once_with("Ann", "ann@example.com", "long enough")

    def test_checkout_and_return(self):
        self.library.check_out.return_value = 42
        response = self.post("/checkout/", {
            "checkout-email": "ann@example.com", "checkout-password": "password",
            "checkout-book_id": "1",
        })
        self.assertEqual(response.status_code, 302)
        self.assertContainsText(self.client.get("/"), "Loan ID: 42")
        self.library.check_out.assert_called_once_with("ann@example.com", "password", 1)
        self.library.return_book.return_value = False
        response = self.post("/return/", {
            "return-email": "ann@example.com", "return-password": "password",
            "return-lending_id": "42",
        })
        self.assertEqual(response.status_code, 302)
        self.assertContainsText(self.client.get("/"), "Return failed")
        self.library.return_book.assert_called_once_with("ann@example.com", "password", 42)

    def test_loans_require_valid_credentials(self):
        credentials = {"loans-email": "ann@example.com", "loans-password": "password"}
        self.library.list_loans.return_value = None
        response = self.post("/loans/", credentials.copy())
        self.assertEqual(response.status_code, 400)
        self.assertContainsText(response, "Invalid email or password.")
        self.library.list_loans.return_value = [(7, "Dune", "2026-01-01")]
        response = self.post("/loans/", credentials.copy())
        self.assertEqual(response.status_code, 200)
        self.assertContainsText(response, "Loan 7: Dune")
        self.library.list_loans.return_value = []
        self.assertContainsText(self.post("/loans/", credentials.copy()), "No open loans.")

    def test_database_failure_is_explicit(self):
        self.library.list_books.side_effect = psycopg2.OperationalError("database unavailable")
        with self.assertLogs("webapp", level="ERROR"):
            response = self.client.get("/")
        self.assertEqual(response.status_code, 503)
        self.assertContainsText(response, "Library unavailable")
        self.assertNotContainsText(response, "database unavailable")


if __name__ == "__main__":
    unittest.main()
