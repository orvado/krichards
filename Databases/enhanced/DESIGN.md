# Library Lending – Flowchart & Pseudocode

## Flowchart (Mermaid)

```mermaid
flowchart TD
    A([Start]) --> B[setup_database: create tables]
    B --> C{Action?}
    C -->|Register| R[Validate name, email, password]
    R --> R2{Email unused?}
    R2 -->|No| RX[Return None]
    R2 -->|Yes| R3[Salt + scrypt hash password, insert member]
    R3 --> C
    C -->|Check out| L1[login: email + password]
    C -->|Return| L2[login: email + password]
    L1 --> V1{Valid?}
    L2 --> V2{Valid?}
    V1 -->|No| F[Denied: return None/False]
    V2 -->|No| F
    V1 -->|Yes| O{Copy available?}
    O -->|No| F
    O -->|Yes| O2[copies - 1, insert lending row]
    O2 --> C
    V2 -->|Yes| T{Open loan owned by member?}
    T -->|No| F
    T -->|Yes| T2[Set return_date, copies + 1]
    T2 --> C
    F --> C
    C -->|Quit| Z([Close connection / End])
```

## Pseudocode

```
setup_database():  create books, members, lending tables if missing

register(name, email, password):
    validate inputs
    if email exists: return None
    store member with hash = salt + scrypt(password, salt)

login(email, password):
    find member by email
    return member_id if scrypt(password, stored salt) == stored hash else None

check_out(email, password, book_id):
    member = login(...)           ; if none: deny
    if book has no copies: deny
    copies -= 1; add lending(book, member, today)

return_book(email, password, lending_id):
    member = login(...)           ; if none: deny
    if no open loan with this id for this member: deny
    set return_date = today; copies += 1
```
