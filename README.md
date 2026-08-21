# eBay-Style Marketplace Desktop Application (CSC2210 OOP2)

A full-featured, layered desktop marketplace application built with **C# (.NET 8)**, **Windows Forms (WinForms)**, **pure ADO.NET**, and **SQL Server**.

---

## 1. Solution Architecture

The solution adheres strictly to separation of concerns:

```
EbaySystem.sln
├── Database.sql                       # Complete SQL Server DDL, constraints, indexes & demo seeds
├── EbaySystem.Core/                   # .NET 8 Class Library (Runs on macOS, Linux, and Windows)
│   ├── Models/
│   │   ├── Enums.cs                   # UserRole, ListingType, ListingStatus, OrderSource
│   │   ├── User.cs                    # User entity with salted hash & wallet balance
│   │   ├── Listing.cs                 # DirectSale & Auction listing model
│   │   ├── Bid.cs                     # Auction bid tracking
│   │   └── Order.cs                   # Purchase & settlement order records
│   ├── Data/
│   │   ├── Db.cs                      # Central ADO.NET connection & command helper
│   │   ├── UserRepository.cs          # Parameterized SQL queries for Users
│   │   ├── ListingRepository.cs       # Search, filter, and inventory management
│   │   ├── BidRepository.cs           # Bidding queries and highest bid lookup
│   │   └── OrderRepository.cs         # Order logging and sales ledger
│   ├── Security/
│   │   └── PasswordSecurity.cs        # Cryptographic salted SHA-256 password hashing
│   └── Services/
│       ├── AuthService.cs             # Registration, login, validation, session
│       ├── ListingService.cs          # Catalog management, search, filters, cancellation
│       ├── TradingService.cs          # Buy Now (SqlTransaction), Bidding & Auction Settlement
│       ├── AdminService.cs            # User audits, listing moderation, platform statistics
│       └── WalletService.cs           # Funds deposit and balance management
├── EbaySystem.WinForms/               # .NET 8 Windows Forms GUI (Windows Desktop)
│   └── Forms/
│       ├── LoginForm.cs               # Authenticate & route to role dashboard
│       ├── RegisterForm.cs            # Buyer/Seller account registration
│       ├── AdminDashboard.cs          # 4 Tabs: Users, Listings, Orders, Statistics
│       ├── SellerDashboard.cs         # 2 Tabs: My Listings, Sales & Orders
│       ├── BuyerDashboard.cs          # 4 Tabs: Browse, My Bids, My Orders, Wallet
│       ├── ListingForm.cs             # Post Direct Sale / Auction listing
│       ├── ListingDetailsForm.cs      # View listing & full bid history table
│       ├── BuyNowForm.cs              # Instant purchase with dynamic total calculation
│       ├── PlaceBidForm.cs            # Auction bid submission with validation
│       ├── AddFundsForm.cs            # Wallet top-up dialog
│       └── UserEditForm.cs            # Admin user edit/deactivate/delete dialog
└── EbaySystem.TestRunner/             # .NET 8 Test Suite & Interactive Terminal CLI
    └── Program.cs                     # Executes all 8 verification scenarios + CLI demo
```

---

## 2. Database Setup (SQL Server / Docker)

### Option A: Running SQL Server in Docker (Mac Apple Silicon / Windows)
Run Azure SQL Edge or MSSQL:
```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong@Passw0rd" \
   -p 1433:1433 --name sqlserver --hostname sqlserver \
   -d mcr.microsoft.com/azure-sql-edge
```

### Option B: Local SQL Server / SQL Server Express (Windows)
Open SQL Server Management Studio (SSMS) or Visual Studio SQL Server Object Explorer.

### Executing `Database.sql`
Run the provided `Database.sql` script against your SQL Server instance:
- Creates `EbayDb` database.
- Creates `Users`, `Listings`, `Bids`, and `Orders` tables with constraints & indexes.
- Seeds demo users:
  - **Admin**: `admin` / `Admin@123` (Balance: $5,000.00)
  - **Seller 1**: `seller_alice` / `Seller@123` (Balance: $1,250.00)
  - **Seller 2**: `seller_bob` / `Seller@123` (Balance: $850.00)
  - **Buyer 1**: `buyer_charlie` / `Buyer@123` (Balance: $2,500.00)
  - **Buyer 2**: `buyer_david` / `Buyer@123` (Balance: $1,800.00)

---

## 3. How to Run

### Running the WinForms Application (Windows):
```bash
dotnet run --project EbaySystem.WinForms
```

### Running the Test Suite / Verification Runner (macOS / Linux / Windows):
```bash
dotnet run --project EbaySystem.TestRunner
```

---

## 4. Verification Test Scenarios (CSC2210 OOP2 Report)

| # | Scenario | Expected Outcome | Verified By |
|---|---|---|---|
| **1** | Register Buyer + Seller, log in as each | Account created with salted SHA-256; login succeeds | `AuthService.RegisterAsync` / `LoginAsync` |
| **2** | Buy 2 of a quantity-3 listing | Stock drops 3 -> 1; Buyer balance -= total; Seller balance += total; Order created | `TradingService.BuyNowAsync` in `SqlTransaction` |
| **3** | Buy with insufficient balance | Purchase blocked with clear message; balances unchanged | `TradingService.BuyNowAsync` |
| **4** | Bid below current highest bid | Bid rejected; bid above highest succeeds | `TradingService.PlaceBidAsync` |
| **5** | Settle/Force-close auction | Highest bidder wins; money moves; listing becomes `Sold`; Order created | `TradingService.CloseAuctionNowAsync` |
| **6** | Auction passes end date with 0 bids | Listing status transitions to `Expired` | `TradingService.SettleAuctionsAsync` |
| **7** | Admin deactivates user | User cannot log in; receives deactivated notice | `AdminService.ToggleUserActiveStatusAsync` |

---

## 5. Architectural Highlights for Course Rubric
- **Zero SQL in UI**: WinForms forms only invoke service interfaces and display results.
- **Pure ADO.NET with Parameterized Queries**: All SQL commands use `SqlParameter` preventing SQL injection.
- **ACID Transactions**: Direct buys and auction settlements execute within `SqlTransaction` with rollback safeguards.
- **Cryptographic Security**: Passwords stored as base64 salted SHA-256 hashes.
