# Flowchart sources (Mermaid — editable)

Paste any block into https://mermaid.live to edit or export, or into a Markdown report that
supports Mermaid.

## 1. Start-up and role routing

```mermaid
flowchart TD
    A([Start program]) --> B[Connect to SQL Server via ADO.NET / Db.cs]
    B --> C[Ensure database and tables exist]
    C --> D{Database empty?}
    D -- yes --> E[Seed demo users and listings]
    D -- no --> F[Settle auctions past their end time]
    E --> F
    F --> G{Main menu / Login Form}
    G -- register --> I[Create buyer or seller account] --> G
    G -- log in --> J[Enter username + password]
    G -- exit --> Z([Exit])
    J --> K{Hash matches and account active?}
    K -- no --> L[Show error] --> G
    K -- yes --> M{Which role?}
    M -- Admin --> N[Admin Dashboard]
    M -- Seller --> O[Seller Dashboard]
    M -- Buyer --> P[Buyer Dashboard]
    N --> Q[Log out] --> G
    O --> Q
    P --> Q
```

## 2. Direct sale — Buy Now

```mermaid
flowchart TD
    A([Buyer chooses Buy now]) --> B[Show active direct-sale listings]
    B --> C[Enter listing ID and quantity]
    C --> D{Listing exists and Active?}
    D -- no --> X[Show error, return to menu]
    D -- yes --> E{Buyer is the seller?}
    E -- yes --> X
    E -- no --> F{Enough quantity in stock?}
    F -- no --> X
    F -- yes --> G{Balance >= price x quantity?}
    G -- no --> X
    G -- yes --> H[SqlTransaction: Buyer balance -= total, seller balance += total]
    H --> I[Listing quantity -= qty]
    I --> J{Quantity now 0?}
    J -- yes --> K[Status = Sold]
    J -- no --> L[Create Order, Source = DirectBuy]
    K --> L
    L --> M[Commit SqlTransaction to SQL Server] --> N([Show receipt])
```

## 3. Auction lifecycle

```mermaid
flowchart TD
    subgraph Seller
      A([Create auction]) --> B[Title, description, category, starting price, duration]
      B --> C[Save listing: Type=Auction, Status=Active, EndsAt=now+duration]
    end
    subgraph Buyer
      D([Place a bid]) --> E{Auction active and not ended?}
      E -- no --> R[Reject bid with reason]
      E -- yes --> F{Bidder is the seller?}
      F -- yes --> R
      F -- no --> G{Amount > current highest bid?}
      G -- no --> R
      G -- yes --> H{Balance covers the bid?}
      H -- no --> R
      H -- yes --> I[Save Bid row in Bids table]
    end
    subgraph Settlement
      J([End time reached or force-close]) --> K{Any bids?}
      K -- no --> P[Status = Expired]
      K -- yes --> L[Pick highest bid, earliest wins ties]
      L --> M{Winner can still pay?}
      M -- no --> P
      M -- yes --> N[Winner balance -= amount, seller balance += amount]
      N --> O[Status = Sold, create Order AuctionWin]
      O --> Q([Notify result])
      P --> Q
    end
    C -.auction visible to buyers.-> D
    I -.time passes.-> J
```

## 4. Build order

```mermaid
flowchart LR
    M1[1. Docker SQL Server container] --> M2[2. Database.sql]
    M2 --> M3[3. Solution + EbaySystem.Core + WinForms]
    M3 --> M4[4. Models: User, Listing, Bid, Order]
    M4 --> M5[5. Data: Db.cs + Repositories]
    M5 --> M6[6. AuthService + Security]
    M6 --> M7[7. ListingService]
    M7 --> M8[8. TradingService: Buy Now]
    M8 --> M9[9. TradingService: Bidding + Settlement]
    M9 --> M10[10. AdminService + WalletService]
    M10 --> M11[11. WinForms Dashboards & Forms]
    M11 --> M12[12. Verification Runner & Report]
```
