Actors

- Visitor: An unauthenticated person browsing or registering.
- Member: A registered person authorized to access their own loans.
- Library operator: A trusted person responsible for the catalog and exceptional lending situations.
- Service operator: A trusted person responsible for deployment, monitoring, recovery, and access to infrastructure. One person may fill both operator roles.
- Email delivery service: An external service proposed for account verification and recovery; it is not currently integrated.

## Assumptions

- This is a basic public-facing library service, not a complete circulation system. Due dates, renewals, reservations, fines, and book delivery are outside this baseline.
- Current behavior allows a member to record a checkout or return themselves. Before launch, the library must decide whether this accurately represents physical handover or whether staff confirmation is required; the system must not claim to verify a physical handover on its own.
- The proposed default is a public catalog, self-service registration with verified email, member-only loan access, and restricted operator functions. These are design proposals, not existing roles or permissions.
- Account recovery needs an email provider. If that service is unavailable, recovery must fail safely and the library needs a documented support path.
- Retention periods, service capacity, library policies, and applicable legal obligations require stakeholder decisions. No claim of legal compliance follows from this document.

## User Scenarios & Testing

The use cases below are independently testable. P1 means required for a basic release; P2 is a useful enhancement that may follow launch if an adequate operational alternative exists. IDs in brackets refer to the requirements section.

### Use Case 01: Browse the catalog (P1; Existing)

- Actor / goal: A visitor sees the books and their current availability. [REQ-001]
- Precondition: The service and database are available.
- Main flow: The visitor opens the home page; the system retrieves and displays each book's ID, title, author, genre, and available-copy count, ordered by title and ID.
- Alternatives: An empty catalog is identified as empty. If the catalog cannot be loaded, the visitor sees a service-unavailable message rather than database details.
- Postcondition: No catalog or loan data changes.
- Acceptance: Given a catalog containing an available and an unavailable book, when a visitor opens it, then both books and their correct counts appear. Given no books, the empty-catalog message appears.

### Use Case 02: Register a member (P1; Partial)

- Actor / goal: A visitor creates a member account. [REQ-002, REQ-010, REQ-011, REQ-012]
- Precondition: The visitor can supply a name, email address, and password.
- Main flow: The visitor submits the registration form; the system validates it, creates an account using a salted password hash, and initiates email verification. After successful verification the person can use member functions.
- Alternatives: Invalid fields are explained without redisplaying the password. Reused email addresses receive a non-enumerating response; the existing interface currently reveals that an email is registered. Expired or invalid verification links cannot verify an account.
- Postcondition: At most one account exists for the normalized email, and an unverified account cannot borrow.
- Acceptance: Given valid, unused details, when registration and verification succeed, then one verified account exists. Given an existing email or invalid input, no second account is created. The current code creates accounts immediately and does not verify email.

### Use Case 03: Authenticate and access the correct account (P1; Partial)

- Actor / goal: A member proves their identity to use protected functions. [REQ-003, REQ-010, REQ-011, REQ-013]
- Precondition: An account exists; for the proposed public flow, its email is verified.
- Main flow: The member supplies credentials; the system verifies them and authorizes only the member's permitted actions.
- Alternatives: Invalid credentials receive a generic failure. Repeated attempts are throttled without permanently locking out legitimate users. Authentication and authorization failures do not expose another account's data.
- Postcondition: Access is limited to the authenticated member. The current interface rechecks credentials for each action and does not provide sign-in sessions.
- Acceptance: Given correct credentials, the member can access their own loans. Given incorrect credentials or an attempt to access another member's loan, the action is denied and no private data is disclosed.

### Use Case 04: Borrow a book (P1; Partial)

- Actor / goal: A member borrows an available book. [REQ-003, REQ-004, REQ-014]
- Precondition: The member is authorized and the book is available; any physical-handover policy has been satisfied.
- Main flow: The member selects a book by ID and submits a request; the system checks availability, creates a loan, reduces available copies by one, and displays the loan ID.
- Alternatives: Invalid credentials, a nonexistent book, or no available copies produce a failure without a loan or count change. If multiple requests compete for the last copy, at most one succeeds.
- Postcondition: A successful request creates one open loan and reduces availability once, together as one transaction.
- Acceptance: Given one available copy and two simultaneous authorized checkout attempts, when both complete, then exactly one loan is created and availability is zero. Existing code implements the database transaction and row lock; production-level concurrent integration testing and any physical-handover control remain necessary.

### Use Case 05: View my open loans (P1; Existing)

- Actor / goal: A member finds the IDs and details needed to manage their own open loans. [REQ-003, REQ-005]
- Precondition: The member supplies valid credentials.
- Main flow: The member requests their loans; the system displays each open loan's ID, title, and borrow date.
- Alternatives: An account with no open loans sees an empty result. Invalid credentials do not reveal loan information.
- Postcondition: No loan or inventory changes.
- Acceptance: Given two members with open loans, when one requests their loans, then only that member's open loans are shown; returned loans are excluded.

### Use Case 06: Return a book (P1; Partial)

- Actor / goal: A member records the return of a book on their own open loan. [REQ-003, REQ-006, REQ-014]
- Precondition: The loan belongs to the member, is open, and any physical-return policy has been satisfied.
- Main flow: The member supplies the loan ID; the system records the return date and increases availability by one.
- Alternatives: An invalid, already returned, or another member's loan is rejected without changing inventory. Repeated or concurrent return requests cannot increase availability more than once.
- Postcondition: Exactly one loan is closed and availability increases once, together as one transaction.
- Acceptance: Given one open loan, when its owner returns it twice, then the first return succeeds, the second fails, and availability rises by exactly one. Current code implements the ownership and open-loan checks; physical receipt is not verified.

### Use Case 07: Recover account access (P1; Proposed)

- Actor / goal: A member who has forgotten their password regains access. [REQ-010, REQ-015]
- Precondition: The member has access to their verified email address.
- Main flow: The member requests recovery, receives a time-limited single-use link, and chooses a new password. The system changes the password and invalidates existing authenticated sessions if sessions are introduced.
- Alternatives: Requests receive the same public response whether or not an account exists. Expired, reused, or invalid links do not change a password; delivery failures are logged without disclosing secrets.
- Postcondition: Only the new password works for subsequent authentication.
- Acceptance: Given a valid recovery link, when used once to set a new password, then the old password fails and the new password succeeds; replaying the link fails.

### Use Case 08: Manage books and inventory (P1; Partial)

- Actor / goal: A library operator maintains a usable and accurate catalog. [REQ-007, REQ-013, REQ-014, REQ-016]
- Precondition: The operator is authorized; the change follows the library's inventory policy.
- Main flow: The operator adds or corrects book details and adjusts inventory through a restricted management process. The system validates the change and records who made it.
- Alternatives: Invalid counts or unauthorized requests are rejected. A book with loan history is not deleted in a way that destroys that history; removal from public display may be used instead.
- Postcondition: The public catalog reflects the permitted change without corrupting existing loans.
- Acceptance: Given an authorized operator, when a valid book is added, then it appears in the catalog. Given a member or visitor, the same management request is denied. Current code provides `add_book` through Python but has no operator authentication or web management feature.

### Use Case 09: Resolve lending and account exceptions (P1; Proposed)

- Actor / goal: A library operator can respond to a member who cannot complete a normal return or account-recovery flow. [REQ-008, REQ-013, REQ-016]
- Precondition: The operator is authorized and verifies the requester's identity using a documented support procedure.
- Main flow: The operator locates only the information necessary for the request, investigates the issue, and records an authorized correction or escalates it.
- Alternatives: If identity or authority cannot be established, no account or loan changes are made. Corrections cannot bypass the one-return-only inventory invariant.
- Postcondition: An authorized change is attributable and the member is informed of the outcome without exposing another member's information.
- Acceptance: Given a verified member and a documented authorized correction, the loan and inventory remain consistent and an audit record identifies the operator and action. Given an unverified request, no change occurs.

### Use Case 10: Protect and operate the public service (P1; Partial)

- Actor / goal: A service operator deploys and maintains the service without exposing credentials or member data. [REQ-009, REQ-010, REQ-011, REQ-012, REQ-013, REQ-016, REQ-017, REQ-018]
- Precondition: A production environment, trusted operator, and documented configuration are available.
- Main flow: The operator configures a production server, HTTPS, persistent secrets, restricted database access, monitoring, updates, and backups; verifies the service and its recovery procedures; and releases it.
- Alternatives: Missing secrets, insecure transport, failed health checks, or an unsuccessful restore block release. On a database outage, the user sees a generic failure and the operator receives actionable diagnostics.
- Postcondition: The service is running with restricted access and can be restored from a tested backup. The current development server and local configuration are not suitable for public release.
- Acceptance: Given a release candidate, when the release checks are executed, then HTTPS, access controls, abuse limits, error handling, backup restoration, and dependency checks pass; failed mandatory checks prevent launch.

### Use Case 11: Search the catalog (P2; Proposed)

- Actor / goal: A visitor finds a book without scanning the entire catalog. [REQ-019]
- Precondition: The catalog is available.
- Main flow: The visitor searches by title, author, or genre and sees matching books and availability.
- Alternatives: No matches produce a clear empty result; malformed or oversized input is rejected safely.
- Postcondition: No data changes.
- Acceptance: Given books with different authors, when a visitor searches for one author, then matching books are displayed and nonmatching books are excluded.

### Edge Cases

- Duplicate registration requests must not create duplicate accounts, including when submitted concurrently or with email capitalization differences.
- An unavailable database must not produce a success message or expose connection details. A failed checkout or return must not leave a partial update.
- Requests containing HTML or script text must be rendered as text, not executable content; state-changing browser requests must be protected against cross-site request forgery.
- Account verification and recovery links must expire, be single-use, and not appear in logs. Rate limits must account for shared networks and not become an easy permanent account-lockout mechanism.
- Any inventory correction must preserve the relationship between available copies and open loans. Total copies are not currently stored, so a safe reconciliation model must be designed before manual adjustments are enabled.
