"""Local Django interface for the PostgreSQL library."""
import logging
import os
import secrets
import sys
from contextlib import contextmanager
from pathlib import Path

from django.conf import settings

BASE_DIR = Path(__file__).resolve().parent
settings.configure(
    SECRET_KEY=secrets.token_urlsafe(32),
    DEBUG=False,
    ALLOWED_HOSTS=["localhost", "127.0.0.1", "[::1]"],
    ROOT_URLCONF=__name__,
    MIDDLEWARE=[
        "django.middleware.security.SecurityMiddleware",
        "django.middleware.common.CommonMiddleware",
        "django.middleware.csrf.CsrfViewMiddleware",
        "django.contrib.messages.middleware.MessageMiddleware",
        "django.middleware.clickjacking.XFrameOptionsMiddleware",
    ],
    INSTALLED_APPS=["django.contrib.messages"],
    MESSAGE_STORAGE="django.contrib.messages.storage.cookie.CookieStorage",
    TEMPLATES=[{
        "BACKEND": "django.template.backends.django.DjangoTemplates",
        "DIRS": [BASE_DIR / "templates"],
        "OPTIONS": {"context_processors": [
            "django.template.context_processors.request",
            "django.contrib.messages.context_processors.messages",
        ]},
    }],
    CSRF_COOKIE_HTTPONLY=True,
    CSRF_COOKIE_SAMESITE="Strict",
)

import django

django.setup()

import psycopg2
from django import forms
from django.contrib import messages
from django.core.management import execute_from_command_line
from django.shortcuts import redirect, render
from django.urls import path
from django.views.decorators.cache import never_cache
from django.views.decorators.http import require_POST

from library import Library

logger = logging.getLogger(__name__)


class CredentialsForm(forms.Form):
    email = forms.EmailField(max_length=100)
    password = forms.CharField(widget=forms.PasswordInput, strip=False)


class RegisterForm(CredentialsForm):
    name = forms.CharField(max_length=100)
    password = forms.CharField(
        min_length=8, widget=forms.PasswordInput, strip=False,
        help_text="At least 8 characters.",
    )


class CheckoutForm(CredentialsForm):
    book_id = forms.IntegerField(min_value=1, label="Book ID")


class ReturnForm(CredentialsForm):
    lending_id = forms.IntegerField(min_value=1, label="Loan ID")


@contextmanager
def open_library():
    dsn = os.environ.get("LIBRARY_DATABASE_URL")
    if not dsn:
        raise RuntimeError("LIBRARY_DATABASE_URL is not configured")
    library = Library(dsn)
    try:
        yield library
    finally:
        library.close()


def page(request, *, active=None, form=None, loans=None, status=200):
    try:
        with open_library() as library:
            books = library.list_books()
    except (psycopg2.Error, RuntimeError):
        logger.exception("Could not load the library catalog")
        return render(request, "error.html", status=503)
    forms_by_name = {
        "register": RegisterForm(prefix="register"),
        "checkout": CheckoutForm(prefix="checkout"),
        "loans": CredentialsForm(prefix="loans"),
        "return": ReturnForm(prefix="return"),
    }
    if active:
        forms_by_name[active] = form
    return render(request, "index.html", {
        "books": books, "forms": forms_by_name, "loans": loans,
    }, status=status)


@never_cache
def index(request):
    return page(request)


@never_cache
@require_POST
def action(request, operation):
    form_types = {
        "register": RegisterForm,
        "checkout": CheckoutForm,
        "loans": CredentialsForm,
        "return": ReturnForm,
    }
    form = form_types[operation](request.POST, prefix=operation)
    if not form.is_valid():
        return page(request, active=operation, form=form, status=400)
    data = form.cleaned_data
    try:
        with open_library() as library:
            if operation == "register":
                result = library.register(data["name"], data["email"], data["password"])
                message = "Account created." if result is not None else "Email is already registered."
            elif operation == "checkout":
                result = library.check_out(data["email"], data["password"], data["book_id"])
                message = f"Book checked out. Loan ID: {result}." if result is not None else (
                    "Checkout failed: check your credentials and book availability."
                )
            elif operation == "return":
                result = library.return_book(data["email"], data["password"], data["lending_id"])
                message = "Book returned." if result else "Return failed: check your credentials and loan ID."
            else:
                loans = library.list_loans(data["email"], data["password"])
    except (psycopg2.Error, RuntimeError):
        logger.exception("Library operation failed")
        return render(request, "error.html", status=503)
    if operation == "loans":
        if loans is None:
            form.add_error(None, "Invalid email or password.")
            return page(request, active=operation, form=form, status=400)
        return page(request, loans=loans)
    messages.info(request, message)
    return redirect("index")


urlpatterns = [
    path("", index, name="index"),
    path("register/", action, {"operation": "register"}),
    path("checkout/", action, {"operation": "checkout"}),
    path("loans/", action, {"operation": "loans"}),
    path("return/", action, {"operation": "return"}),
]

if __name__ == "__main__":
    execute_from_command_line(sys.argv)
