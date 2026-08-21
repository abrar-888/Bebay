# Team Handoff — eBay-Style Marketplace (CSC2210 OOP2 project)

Everything decided so far, so anyone can pick up from here. Read this first, then `PLAN_v2_winforms.md`.

## What the project is

A desktop marketplace with three roles — **Admin, Buyer, Seller** — where sellers can list items
either for **direct sale (buy now)** or for **auction (timed bidding)**.

## Tech stack (already decided)

| Part | Choice |
|---|---|
| UI | **WinForms**, .NET 8 (`net8.0-windows`) — Windows only |
| Logic + data | **ADO.NET** (`Microsoft.Data.SqlClient`, hand-written SQL, parameterised) |
| Database | **Microsoft SQL Server** running in Docker, port 1433 |
| IDE | Rider (Mac) / Visual Studio or Rider (Windows) |

Connection string used everywhere:
```
Server=localhost,1433;Database=EbayDb;User Id=sa;Password=Ebay!Pass123;TrustServerCertificate=True
```

Start the database:
- **Windows:** `docker run -d --name ebay-sql -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=Ebay!Pass123" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest`
- **macOS (Apple Silicon):** `docker run -d --name ebay-sql -e "ACCEPT_EULA=1" -e "MSSQL_SA_PASSWORD=Ebay!Pass123" -p 1433:1433 mcr.microsoft.com/azure-sql-edge:latest`

Then run `Database.sql` once (creates `EbayDb`, 4 tables, demo rows).

## Solution structure — do NOT deviate, this is what lets Mac + Windows work together

```
EbaySystem.sln
├── EbaySystem.Core       net8.0        (builds on macOS too)
│   ├── Models/           User, Listing, Bid, Order + enums
│   ├── Data/             Db.cs, UserRepository, ListingRepository, BidRepository, OrderRepository
│   ├── Security/         PasswordSecurity.cs
│   └── Services/         AuthService, ListingService, TradingService, AdminService, WalletService
├── EbaySystem.WinForms   net8.0-windows  (references Core)
│   └── Forms/            LoginForm, RegisterForm, AdminDashboard, SellerDashboard,
│                         BuyerDashboard, ListingForm, ListingDetailsForm, BuyNowForm,
│                         PlaceBidForm, AddFundsForm, UserEditForm
└── EbaySystem.TestRunner net8.0        (Verification test suite)
    └── Program.cs
```

Two hard rules: **no SQL inside a form**, **no MessageBox inside a service**.
Services return `(bool Success, string Message)`; the form displays the message.

## Who does what

- **Abrar (Mac)** — Docker + `Database.sql` + `EbaySystem.Core` (models, repositories, services);
  ER diagram and SQL chapter of the report.
- **Teammate B (Windows)** — `EbaySystem.WinForms` project; `LoginForm`, `RegisterForm`,
  `AdminDashboard` (tabs: Users / Listings / Orders / Statistics), `UserEditForm`.
- **Teammate C (Windows)** — `BuyerDashboard` (Browse / My Bids / My Orders / Wallet),
  `SellerDashboard` (My Listings / Sales), `ListingForm`, `BuyNowForm`, `PlaceBidForm`,
  `AddFundsForm`, `ListingDetailsForm`.

## Business rules the forms must respect

1. Buy now: total = price × quantity; buyer balance must cover it; money moves buyer → seller;
   quantity decreases; status becomes `Sold` at 0. Cannot buy your own listing.
2. Bid: auction must be Active and not past `EndsAt`; amount must beat the current highest bid;
   bidder's balance must cover it; cannot bid on your own auction.
3. Auction settlement (on dashboard load or when seller/admin force-closes): highest bid wins,
   earliest bid breaks ties, money moves, an Order with `Source='AuctionWin'` is created;
   no bids or the winner can't pay → status `Expired`.
4. Sellers cannot cancel an auction that already has bids; admins can.
5. Passwords are stored as salted SHA-256 — never plain text.

## Validation checklist (the rubric grades this)

Required fields; username ≥ 3 chars; password ≥ 4; valid email; price > 0; quantity ≥ 1;
bid > highest; auction end date in the future; unique username; deactivated users can't log in;
every query parameterised (`@Username`) to prevent SQL injection. Use `ErrorProvider` on forms.

## Verification Scenarios for Report Chapter 04

1. Register buyer + seller, log in as each.
2. Buy 2 of a quantity-3 listing → balances, stock and Orders table all update.
3. Buy with insufficient balance → blocked with a message.
4. Two buyers bid; a bid below the highest is rejected.
5. Force-close the auction → highest bidder wins, order created.
6. Auction with no bids passes its end time → `Expired`.
7. Admin deactivates a user → that user can no longer log in.
