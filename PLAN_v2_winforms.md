# eBay-Style Marketplace — Plan v2 (WinForms + ADO.NET + SQL Server)

Course: CSC2210 OOP2. Rubric wants a **C# GUI desktop application with database integration**,
plus a report containing Introduction, User Story, ER Diagram, SQL Queries and Screenshots.

---

## 0. Tech decisions

| Item | Choice | Why |
|---|---|---|
| UI | **WinForms** (.NET 8, `net8.0-windows`) | what the course expects; built/demoed on the Windows laptops |
| Data access | **ADO.NET** (`SqlConnection`, `SqlCommand`, parameters) | the report needs a "SQL Queries" chapter; you control every query |
| Database | **SQL Server** in Docker (`azure-sql-edge` on M1, `mssql/server:2022` on Windows) | free, same connection string for everyone |
| Source control | one GitHub repo, a branch per person | three people editing at once |

### Solution layout (this is what lets the Mac + Windows team work together)

```
EbaySystem.sln
├── EbaySystem.Core        (net8.0  – class library, builds on macOS AND Windows)
│   ├── Models/            User, Listing, Bid, Order, enums
│   ├── Data/              Db.cs (connection), UserRepository, ListingRepository,
│   │                      BidRepository, OrderRepository   ← all the SQL lives here
│   └── Services/          AuthService, ListingService, TradingService, AdminService, WalletService
└── EbaySystem.WinForms    (net8.0-windows – the GUI, Windows only)
    └── Forms/             LoginForm, RegisterForm, AdminDashboard, SellerDashboard,
                           BuyerDashboard, ListingForm, ListingDetailsForm,
                           BuyNowForm, PlaceBidForm, AddFundsForm, UserEditForm
```

Abrar works on `EbaySystem.Core` from the Mac; the Windows teammates build the forms on top.
**Rule: no SQL in a form, no `MessageBox` in a service.**

---

## 1. Roles and features

- **Admin** — manage users (create, activate/deactivate, change role, delete), view/remove any
  listing, force-close auctions, view all orders, platform statistics.
- **Seller** — post direct-sale items (price + quantity) or auctions (start price + end date),
  see own listings and bids, close an auction early, cancel a listing, see sales.
- **Buyer** — browse/search, view details, buy now, place bids, see own bids (leading/outbid),
  order history, wallet top-up.

## 2. Business rules

1. Buy now: `total = price × quantity`, balance must cover it, money moves buyer → seller,
   quantity decreases, `Status = 'Sold'` at 0. Cannot buy your own listing.
2. Bid: auction Active, not past `EndsAt`, amount > current highest, balance covers it,
   cannot bid on your own auction.
3. Settlement (on dashboard load or force-close): highest bid wins (earliest bid breaks ties),
   money moves, `Order(Source='AuctionWin')` created; no bids or winner can't pay → `Expired`.
4. Seller cannot cancel an auction that has bids; admin can.
5. Passwords stored as salted SHA-256, never plain text.

## 3. Validation (rubric scores this explicitly — do it in the forms *and* the services)

- Required fields, min lengths (username ≥ 3, password ≥ 4), valid email format.
- Numeric fields: price > 0, quantity ≥ 1, bid > current highest — use `decimal.TryParse`,
  `NumericUpDown`, and an `ErrorProvider` next to each field.
- Auction end date must be in the future (`DateTimePicker` with a minimum date).
- Duplicate username rejected; login rejects wrong password and deactivated accounts.
- All SQL goes through **parameters** (`@Username`) — no string concatenation (SQL injection).
- Every service returns `(bool Success, string Message)` and the form shows the message.

---

## 4. Build order — do these one at a time

| Step | What you build | Done when |
|---|---|---|
| 1 | SQL Server container running in Docker | `docker ps` shows it Up on port 1433 |
| 2 | Run `Database.sql` to create `EbayDb` + 4 tables + demo rows | tables visible in Rider's Database window |
| 3 | Create the solution: `EbaySystem.Core` class library + `EbaySystem.WinForms` app, add `Microsoft.Data.SqlClient` to Core | both projects compile |
| 4 | `Models/` — User, Listing, Bid, Order + enums (plain classes) | compiles |
| 5 | `Data/Db.cs` — connection string + helper to open a `SqlConnection` | a test query returns a row |
| 6 | `UserRepository` — GetByUsername, Insert, GetAll, UpdateActive, UpdateRole, Delete, UpdateBalance | can read/write users from a test |
| 7 | `AuthService` — Register (validation + salted SHA-256), Login, CurrentUser | login works against the DB |
| 8 | `LoginForm` + `RegisterForm`, routing to a stub dashboard per role | first GUI run end-to-end |
| 9 | `ListingRepository` — Insert, GetActive (with seller + highest bid), Search, GetById, GetBySeller, UpdateStatus, UpdateQuantity | queries return correct rows |
| 10 | `ListingService` + `SellerDashboard` + `ListingForm` | seller can post both listing kinds |
| 11 | `OrderRepository` + `TradingService.BuyNow` (inside a `SqlTransaction`) | a purchase moves money and stock |
| 12 | `BuyerDashboard` (browse/search grid) + `BuyNowForm` | buyer can buy from the GUI |
| 13 | `BidRepository` + `TradingService.PlaceBid` + `PlaceBidForm` + My Bids tab | bidding with all validations |
| 14 | `TradingService.SettleAuctions` + `CloseAuctionNow` | expired auction produces a winner and an order |
| 15 | `AdminService` + `AdminDashboard` (4 tabs) + `UserEditForm` | admin can manage everything |
| 16 | Polish: `ErrorProvider` validation, DataGridView formatting, `AddFundsForm`, logout | app is demo-ready |
| 17 | Report: intro, user stories, ER diagram, SQL queries chapter, screenshots | submission ready |

---

## 5. Team split (3 people)

- **Person A (Abrar, Mac)** — Core: Models, Db, all repositories, the SQL script, ER diagram.
- **Person B (Windows)** — AuthService + Login/Register forms + AdminDashboard + UserEditForm.
- **Person C (Windows)** — TradingService + Buyer/Seller dashboards + Buy/Bid/AddFunds forms.

---

## 6. Test scenarios for the report (Verification section)

1. Register buyer + seller, log in as each.
2. Buy 2 of a quantity-3 listing → balances, stock and Orders table all update (show the SQL rows).
3. Buy with insufficient balance → blocked with a message.
4. Two buyers bid; a bid below the highest is rejected.
5. Force-close the auction → highest bidder wins, order created.
6. Auction with no bids passes its end time → `Expired`.
7. Admin deactivates a user → that user can no longer log in.
8. Statistics tab matches `SELECT COUNT(*)` results run directly in the database.
