
## Requirements

### Functional Requirements

- REQ-001: The service must display the catalog, book IDs, descriptive fields, and available-copy counts, including an explicit empty state.
- REQ-002: The service must validate registration fields, normalize email consistently, prevent duplicate accounts, store a salted password hash rather than a plaintext password, and require successful email verification before member actions.
- REQ-003: The service must authenticate each protected action and allow members to view and modify only their own loans; failures must not reveal private data.
- REQ-004: Checkout must create one open loan and decrement available copies in the same transaction, only when a copy is available; competing requests must not oversubscribe inventory.
- REQ-005: The service must show the authenticated member's open loan IDs, titles, and borrow dates, or an explicit empty state.
- REQ-006: Return must close only an open loan owned by the authenticated member and increment available copies exactly once in the same transaction.
- REQ-007: Authorized library operators must be able to add and correct catalog entries and manage inventory using a documented restricted process. Existing loan history must be preserved.
- REQ-008: An authorized operator must have a documented, identity-verified support process for account and loan exceptions; corrections must preserve loan and inventory integrity and be auditable.
- REQ-009: The service must show a generic service-unavailable response for infrastructure failures and record useful operational diagnostics without exposing internal details to visitors.
- REQ-010: Authentication and account-recovery endpoints must use generic responses where needed to prevent account enumeration, enforce abuse controls, and never expose passwords, hashes, or recovery tokens.
- REQ-011: Public traffic must use HTTPS. Credentials and private member data must be protected in transit and at rest, and production secrets must be persistent, access-controlled, and stored outside source code.
- REQ-012: The service must validate inputs, escape untrusted output, protect state-changing requests against cross-site request forgery, and prevent sensitive responses from being stored in shared caches.
- REQ-013: Member, library-operator, and service-operator capabilities must be restricted to the minimum required privileges, with authorization enforced on the server for every protected action.
- REQ-014: The system must enforce nonnegative availability and atomic lending updates, and provide an inventory reconciliation process that accounts for open loans and authorized adjustments.
- REQ-015: Account recovery must use expiring, single-use verification links, prevent account enumeration, invalidate existing sessions if sessions exist, and provide a safe support path for failed delivery.
- REQ-016: The service must record security-relevant and privileged events with enough context for investigation, restrict access to those records, and exclude passwords, verification links, and other secrets.
- REQ-017: Before release, operators must configure a production application server, allowed hosts, persistent signing keys, least-privilege database credentials, dependency maintenance, monitoring, backups, and a tested restore procedure.
- REQ-018: Before release, stakeholders must approve a privacy notice and documented policies for collection, access, retention, deletion, incident response, and physical checkout/return confirmation; the implementation must follow those policies.
- REQ-019: A visitor should be able to search by title, author, or genre and see a clear no-results state. This enhancement is not required for the initial release if catalog browsing remains practical.

### Key Entities

- Book: ID, title, author, genre, and available-copy count. A future inventory model must also support safe reconciliation.
- Member: ID, name, normalized unique email, join date, and password hash; proposed verification status is not yet stored.
- Loan: ID linking a book and member, borrow date, and optional return date; a missing return date means the loan is open.
- Verification or recovery request: Proposed short-lived, single-use proof associated with a member account; its secret must not be stored or logged in plaintext.
- Audit event: Proposed record of relevant security or operator activity, its outcome, time, and responsible actor, without passwords or tokens.

## Data Flow Diagram

### Level 0: Current application

This is a logical data flow diagram, not a control-flow chart. Rectangles are external actors, rounded nodes are processes, and cylinders are data stores. Browser interactions cross the public-to-application trust boundary; database operations cross the application-to-database boundary. The currently supported deployment is local, so the first boundary is not presently a secure public internet boundary.

```mermaid
flowchart LR
    Visitor[Visitor or member]
    Operator[Local operator]
    subgraph APP["Application boundary: Django interface and Library"]
        P1([1. Browse catalog])
        P2([2. Register and authenticate])
        P3([3. Manage member loans])
        P4([4. Add book via Python])
    end
    subgraph DB["Database boundary: PostgreSQL"]
        Books[(D1: Books)]
        Members[(D2: Members)]
        Loans[(D3: Lending)]
    end
    Visitor -->|Catalog request| P1
    P1 -->|Catalog and availability| Visitor
    Books -->|Book details and counts| P1
    Visitor -->|Registration or credentials| P2
    P2 -->|Registration or authentication result| Visitor
    P2 -->|Member record and password hash| Members
    Members -->|Member record and password hash| P2
    P2 -->|Authenticated member identity| P3
    Visitor -->|Book or loan ID and credentials| P3
    P3 -->|Loan list or operation result| Visitor
    Books -->|Book details and availability| P3
    P3 -->|Updated availability| Books
    Loans -->|Owned open loans| P3
    P3 -->|New loan or return date| Loans
    Operator -->|Book details and copies| P4
    P4 -->|New book record| Books
    P4 -->|Book ID or error| Operator
```

In the current implementation process 2 is a logical function called by process 3 on each protected operation, not a separate sign-in service. Book and loan changes are transactional; the operator path is a direct Python capability, not a public management screen.

### Proposed public-release additions

```mermaid
flowchart LR
    Person[Visitor or member]
    Librarian[Library operator]
    Sysop[Service operator]
    Email[Email delivery service]
    subgraph PUBLIC["Public application boundary"]
        Access([5. Verify and recover accounts])
        Admin([6. Authorize and manage catalog and exceptions])
        Guard([7. Protect requests and record events])
    end
    subgraph PROTECTED["Protected data and operations boundary"]
        Accounts[(D2: Member accounts)]
        Tokens[(D4: Verification and recovery requests)]
        Inventory[(D1 and D3: Books and loans)]
        Audit[(D5: Security and operator events)]
        Backup[(D6: Protected backups)]
    end
    Person -->|Verification or recovery request| Access
    Access -->|Generic response and account outcome| Person
    Access -->|Verification or recovery message| Email
    Email -->|Delivery status| Access
    Email -->|Verification or recovery link| Person
    Access <-->|Account status and password changes| Accounts
    Access <-->|Token issue and consumption| Tokens
    Librarian -->|Authorized catalog or support request| Admin
    Admin -->|Result| Librarian
    Admin <-->|Authorized changes and history| Inventory
    Person -->|Public and member requests| Guard
    Guard -->|Response or abuse rejection| Person
    Guard -->|Security events| Audit
    Access -->|Account security events| Audit
    Admin -->|Privileged action events| Audit
    Sysop -->|Deployment, monitoring and restore requests| Guard
    Guard -->|Operational status| Sysop
    Sysop -->|Backup and restore operations| Backup
    Inventory -->|Protected backup data| Backup
    Accounts -->|Protected backup data| Backup
    Backup -->|Restored data after authorized recovery| Inventory
    Backup -->|Restored data after authorized recovery| Accounts
```

This second diagram describes additions, not existing services. It omits low-level network routing: HTTPS, authorization, abuse protection, and secret management apply across the relevant flows. An email service receives the destination and delivery content; its access and retention need evaluation. Backups and audit records require restricted access and retention policies.

## Success Criteria

### Measurable Outcomes

- SC-001: All acceptance scenarios for P1 use cases pass before public launch, including unauthorized access, duplicate requests, and failure cases.
- SC-002: In a simultaneous checkout test with one available copy, exactly one request succeeds and the final count is zero; repeated and concurrent returns increment the count exactly once.
- SC-003: In a usability test, at least 90% of five representative participants can find a book, register, view their loan, and complete the approved checkout and return process without assistance. This is a proposed pilot target.
- SC-004: Before launch, a clean environment can be restored from a backup and the restored catalog, member records, and loan state are verified against the backup.
- SC-005: Every mandatory production release check in Use Case 10 passes, and privacy, incident response, and physical-handover policies are approved. No internet deployment occurs while a mandatory check is failing.

## Suggested Verification and Release Order

1. Agree on the physical-handover policy and inventory reconciliation model; define the operator support procedure and privacy policies.
2. Implement account verification and recovery, abuse controls, operator authorization, safe inventory management, and security event logging.
3. Configure HTTPS and production infrastructure, secrets, database privileges, backups, monitoring, and dependency updates.
4. Test with a real isolated PostgreSQL database, including concurrent checkout and return, rollback on failure, authorization, account recovery, and backup restoration. Existing web tests mock the library and do not establish these database guarantees.
5. Conduct the P1 acceptance and pilot usability tests; resolve failures and review deployment readiness before public access.
