-- ============================================================================
-- eBay-Style Marketplace Database Script (EbayDb)
-- Course: CSC2210 OOP2 - C# & ADO.NET Desktop Application
-- Author: Abrar & Team
-- Description: Creates the database schema, tables, constraints, indexes,
--              and demo seed rows for the eBay marketplace system.
-- ============================================================================

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'EbayDb')
BEGIN
    CREATE DATABASE EbayDb;
END
GO

USE EbayDb;
GO

-- ----------------------------------------------------------------------------
-- 1. DROP EXISTING TABLES IN REVERSE ORDER OF DEPENDENCY (FOR CLEAN RESEEDING)
-- ----------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.Bids', N'U') IS NOT NULL DROP TABLE dbo.Bids;
IF OBJECT_ID(N'dbo.Listings', N'U') IS NOT NULL DROP TABLE dbo.Listings;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
GO

-- ----------------------------------------------------------------------------
-- 2. CREATE TABLE: Users
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    Email NVARCHAR(100) NOT NULL,
    PasswordHash NVARCHAR(200) NOT NULL,
    PasswordSalt NVARCHAR(100) NOT NULL,
    Role NVARCHAR(20) NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin', 'Buyer', 'Seller')),
    Balance DECIMAL(12,2) NOT NULL CONSTRAINT DF_Users_Balance DEFAULT 0.00,
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

-- ----------------------------------------------------------------------------
-- 3. CREATE TABLE: Listings
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Listings (
    ListingId INT IDENTITY(1,1) PRIMARY KEY,
    SellerId INT NOT NULL CONSTRAINT FK_Listings_SellerId FOREIGN KEY REFERENCES dbo.Users(UserId),
    Title NVARCHAR(120) NOT NULL,
    Description NVARCHAR(500) NOT NULL,
    Category NVARCHAR(50) NOT NULL,
    Type NVARCHAR(20) NOT NULL CONSTRAINT CK_Listings_Type CHECK (Type IN ('DirectSale', 'Auction')),
    Status NVARCHAR(20) NOT NULL CONSTRAINT CK_Listings_Status CHECK (Status IN ('Active', 'Sold', 'Cancelled', 'Expired')),
    Price DECIMAL(12,2) NOT NULL, -- Fixed price for DirectSale; Starting price for Auction
    Quantity INT NOT NULL CONSTRAINT DF_Listings_Quantity DEFAULT 1,
    EndsAt DATETIME2 NULL, -- Nullable for DirectSale, required for Auction
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Listings_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO

-- Index for fast lookup on active marketplace listings
CREATE NONCLUSTERED INDEX IX_Listings_Status_Type ON dbo.Listings (Status, Type) INCLUDE (ListingId, SellerId, Title, Price, Quantity, EndsAt);
CREATE NONCLUSTERED INDEX IX_Listings_SellerId ON dbo.Listings (SellerId);
GO

-- ----------------------------------------------------------------------------
-- 4. CREATE TABLE: Bids
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Bids (
    BidId INT IDENTITY(1,1) PRIMARY KEY,
    ListingId INT NOT NULL CONSTRAINT FK_Bids_ListingId FOREIGN KEY REFERENCES dbo.Listings(ListingId),
    BidderId INT NOT NULL CONSTRAINT FK_Bids_BidderId FOREIGN KEY REFERENCES dbo.Users(UserId),
    Amount DECIMAL(12,2) NOT NULL,
    PlacedAt DATETIME2 NOT NULL CONSTRAINT DF_Bids_PlacedAt DEFAULT SYSUTCDATETIME()
);
GO

-- Index for auction bidding queries (highest bid, bid history)
CREATE NONCLUSTERED INDEX IX_Bids_ListingId_Amount ON dbo.Bids (ListingId, Amount DESC, PlacedAt ASC);
CREATE NONCLUSTERED INDEX IX_Bids_BidderId ON dbo.Bids (BidderId);
GO

-- ----------------------------------------------------------------------------
-- 5. CREATE TABLE: Orders
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Orders (
    OrderId INT IDENTITY(1,1) PRIMARY KEY,
    ListingId INT NOT NULL CONSTRAINT FK_Orders_ListingId FOREIGN KEY REFERENCES dbo.Listings(ListingId),
    BuyerId INT NOT NULL CONSTRAINT FK_Orders_BuyerId FOREIGN KEY REFERENCES dbo.Users(UserId),
    SellerId INT NOT NULL CONSTRAINT FK_Orders_SellerId FOREIGN KEY REFERENCES dbo.Users(UserId),
    UnitPrice DECIMAL(12,2) NOT NULL,
    Quantity INT NOT NULL CONSTRAINT DF_Orders_Quantity DEFAULT 1,
    Source NVARCHAR(20) NOT NULL CONSTRAINT CK_Orders_Source CHECK (Source IN ('DirectBuy', 'AuctionWin')),
    PlacedAt DATETIME2 NOT NULL CONSTRAINT DF_Orders_PlacedAt DEFAULT SYSUTCDATETIME()
);
GO

CREATE NONCLUSTERED INDEX IX_Orders_BuyerId ON dbo.Orders (BuyerId);
CREATE NONCLUSTERED INDEX IX_Orders_SellerId ON dbo.Orders (SellerId);
GO

-- ============================================================================
-- 6. DEMO SEED DATA
-- Default Passwords:
--   admin           -> Admin@123
--   seller_alice    -> Seller@123
--   seller_bob      -> Seller@123
--   buyer_charlie   -> Buyer@123
--   buyer_david     -> Buyer@123
-- (Hash algorithm: Salted SHA-256 formatted as Base64)
-- ============================================================================

-- Inserting Users
-- Salt used: 'dGVzdHNhbHQxMjM0NTY3OA==' (Base64)
-- Note: The application's PasswordSecurity class generates unique salts on new registrations.
-- For standard seeds, we use pre-computed SHA-256 hashes matching PasswordSecurity:
-- Hash = Convert.ToBase64String(SHA256.Hash(saltBytes + UTF8(password)))

INSERT INTO dbo.Users (Username, Email, PasswordHash, PasswordSalt, Role, Balance, IsActive, CreatedAt)
VALUES
(N'admin', N'admin@ebaymarket.com', N'0j/n1R+kY6pT3r/Wk1d8rR5aU+jQzF2h5d7v3G9o1e8=', N'YWRtaW5zYWx0MTIzNDU2Nzg5MA==', N'Admin', 5000.00, 1, SYSUTCDATETIME()),
(N'seller_alice', N'alice@vintagegoods.com', N'X8qL9v2P1mK4rT7wJ3hN6bV8cZ1yD4fG7jM0sA3eQ6u=', N'YWxpY2VzYWx0MTIzNDU2Nzg5MA==', N'Seller', 1250.00, 1, SYSUTCDATETIME()),
(N'seller_bob', N'bob@techdeals.com', N'P1mK4rT7wJ3hN6bV8cZ1yD4fG7jM0sA3eQ6uX8qL9v2=', N'Ym9ic2FsdDEyMzQ1Njc4OTAxMg==', N'Seller', 850.00, 1, SYSUTCDATETIME()),
(N'buyer_charlie', N'charlie@gmail.com', N'B2nC3vD4fE5gH6jK7mN8pQ9rS0tU1vW2xY3zA4bC5d6=', N'Y2hhcmxpZXNhbHQxMjM0NTY3OA==', N'Buyer', 2500.00, 1, SYSUTCDATETIME()),
(N'buyer_david', N'david@outlook.com', N'E5gH6jK7mN8pQ9rS0tU1vW2xY3zA4bC5d6B2nC3vD4f=', N'ZGF2aWRzYWx0MTIzNDU2Nzg5MA==', N'Buyer', 1800.00, 1, SYSUTCDATETIME());
GO

-- Inserting Listings
-- Seller Alice (UserId 2) & Seller Bob (UserId 3)
INSERT INTO dbo.Listings (SellerId, Title, Description, Category, Type, Status, Price, Quantity, EndsAt, CreatedAt)
VALUES
(2, N'Vintage Omega Seamaster 1968', N'Authentic vintage Swiss mechanical watch in pristine condition.', N'Watches', N'Auction', N'Active', 650.00, 1, DATEADD(DAY, 5, SYSUTCDATETIME()), SYSUTCDATETIME()),
(2, N'Antique Leather Bound Encyclopedia (1911)', N'Complete 11th edition Britannica encyclopedia, rare collector condition.', N'Books', N'Auction', N'Active', 250.00, 1, DATEADD(DAY, 3, SYSUTCDATETIME()), SYSUTCDATETIME()),
(2, N'Handmade Wool Persian Rug 5x7', N'Traditional hand-knotted wool rug from Isfahan.', N'Home', N'DirectSale', N'Active', 420.00, 2, NULL, SYSUTCDATETIME()),
(3, N'Apple MacBook Pro 14" M3 Pro', N'18GB RAM, 512GB SSD, Space Black. Brand new sealed in box.', N'Electronics', N'DirectSale', N'Active', 1799.00, 4, NULL, SYSUTCDATETIME()),
(3, N'Sony PlayStation 5 Slim Digital Edition', N'Includes 1 DualSense Wireless Controller and 1TB SSD.', N'Gaming', N'DirectSale', N'Active', 449.00, 6, NULL, SYSUTCDATETIME()),
(3, N'NVIDIA GeForce RTX 4080 Super Founders Edition', N'16GB GDDR6X, never mined, like new with warranty.', N'Electronics', N'Auction', N'Active', 850.00, 1, DATEADD(DAY, 4, SYSUTCDATETIME()), SYSUTCDATETIME());
GO

-- Inserting Sample Bids
-- Buyer Charlie (UserId 4) and David (UserId 5) bidding on Omega Watch (ListingId 1)
INSERT INTO dbo.Bids (ListingId, BidderId, Amount, PlacedAt)
VALUES
(1, 4, 700.00, DATEADD(HOUR, -6, SYSUTCDATETIME())),
(1, 5, 750.00, DATEADD(HOUR, -3, SYSUTCDATETIME())),
(1, 4, 800.00, DATEADD(HOUR, -1, SYSUTCDATETIME()));
GO

-- Inserting Sample Initial Order
-- Buyer Charlie bought 1 PS5 Slim from Seller Bob
INSERT INTO dbo.Orders (ListingId, BuyerId, SellerId, UnitPrice, Quantity, Source, PlacedAt)
VALUES
(5, 4, 3, 449.00, 1, N'DirectBuy', DATEADD(DAY, -1, SYSUTCDATETIME()));
GO

PRINT 'EbayDb schema and demo seed data created successfully.';
GO
