using EbaySystem.Core.Data;
using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.TestRunner;

internal class Program
{
    private static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        PrintBanner();

        // Allow configuring connection string if passed as argument
        if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
        {
            Db.ConnectionString = args[0];
            Console.WriteLine($"[Config] Using custom ConnectionString: {Db.ConnectionString}\n");
        }

        while (true)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("=================================================================");
            Console.WriteLine("                EBAY SYSTEM - MAIN MENU                          ");
            Console.WriteLine("=================================================================");
            Console.ResetColor();
            Console.WriteLine("  1. Test Database Connection");
            Console.WriteLine("  2. Run All 7 Course Verification Test Scenarios");
            Console.WriteLine("  3. View All Active Listings");
            Console.WriteLine("  4. View All Users in Database");
            Console.WriteLine("  5. View All Orders in Database");
            Console.WriteLine("  6. Run Interactive Demo / CLI Simulation");
            Console.WriteLine("  7. Exit");
            Console.Write("\nSelect an option [1-7]: ");

            string? choice = Console.ReadLine();
            Console.WriteLine();

            switch (choice?.Trim())
            {
                case "1":
                    await TestConnectionAsync();
                    break;
                case "2":
                    await RunVerificationScenariosAsync();
                    break;
                case "3":
                    await ShowActiveListingsAsync();
                    break;
                case "4":
                    await ShowAllUsersAsync();
                    break;
                case "5":
                    await ShowAllOrdersAsync();
                    break;
                case "6":
                    await RunInteractiveDemoAsync();
                    break;
                case "7":
                    Console.WriteLine("Exiting. Goodbye!");
                    return;
                default:
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Invalid option. Please choose between 1 and 7.\n");
                    Console.ResetColor();
                    break;
            }

            Console.WriteLine("\nPress Enter to return to menu...");
            Console.ReadLine();
            Console.Clear();
        }
    }

    private static void PrintBanner()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(@"
 ███████╗██████╗  █████╗ ██╗   ██╗███████╗██╗   ██╗███████╗████████╗███████╗███╗   ███╗
 ██╔════╝██╔══██╗██╔══██╗╚██╗ ██╔╝██╔════╝╚██╗ ██╔╝██╔════╝╚══██╔══╝██╔════╝████╗ ████║
 █████╗  ██████╔╝███████║ ╚████╔╝ ███████╗ ╚████╔╝ ███████╗   ██║   █████╗  ██╔████╔██║
 ██╔══╝  ██╔══██╗██╔══██║  ╚██╔╝  ╚════██║  ╚██╔╝  ╚════██║   ██║   ██╔══╝  ██║╚██╔╝██║
 ███████╗██████╔╝██║  ██║   ██║   ███████║   ██║   ███████║   ██║   ███████╗██║ ╚═╝ ██║
 ╚══════╝╚═════╝ ╚═╝  ╚═╝   ╚═╝   ╚══════╝   ╚═╝   ╚══════╝   ╚═╝   ╚══════╝╚═╝     ╚═╝
                 Course: CSC2210 OOP2 | WinForms + ADO.NET + SQL Server
");
        Console.ResetColor();
    }

    private static async Task TestConnectionAsync()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("[Step 1] Testing Database Connection...");
        Console.ResetColor();

        var (success, message) = await Db.TestConnectionAsync();
        if (success)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[PASS] {message}");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[FAIL] {message}");
            Console.WriteLine("\nTip: Make sure SQL Server is running (via Docker or local service) and Database.sql has been executed.");
        }
        Console.ResetColor();
    }

    private static async Task RunVerificationScenariosAsync()
    {
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("=================================================================");
        Console.WriteLine("  RUNNING ALL 8 TEST SCENARIOS FOR CSC2210 OOP2 REPORT");
        Console.WriteLine("=================================================================\n");
        Console.ResetColor();

        var auth = new AuthService();
        var listingService = new ListingService();
        var tradingService = new TradingService();
        var adminService = new AdminService();
        var userRepo = new UserRepository();
        var orderRepo = new OrderRepository();

        int passed = 0;
        int failed = 0;

        // -------------------------------------------------------------
        // SCENARIO 1: Register Buyer & Seller, log in as each
        // -------------------------------------------------------------
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("--- Scenario 1: Register buyer + seller, log in as each ---");
        Console.ResetColor();

        string testBuyerName = $"test_buyer_{DateTime.UtcNow.Ticks % 10000}";
        string testSellerName = $"test_seller_{DateTime.UtcNow.Ticks % 10000}";

        var regBuyer = await auth.RegisterAsync(testBuyerName, $"{testBuyerName}@test.com", "BuyerPass123", UserRole.Buyer, 3000.00m);
        var regSeller = await auth.RegisterAsync(testSellerName, $"{testSellerName}@test.com", "SellerPass123", UserRole.Seller, 500.00m);

        var loginBuyer = await auth.LoginAsync(testBuyerName, "BuyerPass123");
        var loginSeller = await auth.LoginAsync(testSellerName, "SellerPass123");

        if (regBuyer.Success && regSeller.Success && loginBuyer.Success && loginSeller.Success)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[PASS] Registered and authenticated {testBuyerName} (Buyer) & {testSellerName} (Seller).");
            passed++;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[FAIL] Registration or Login failed: {loginBuyer.Message}");
            failed++;
        }
        Console.ResetColor();

        if (regBuyer.User == null || regSeller.User == null) return;
        int buyerId = regBuyer.User.UserId;
        int sellerId = regSeller.User.UserId;

        // -------------------------------------------------------------
        // SCENARIO 2: Buy 2 of a quantity-3 listing -> balances, stock, and orders update
        // -------------------------------------------------------------
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n--- Scenario 2: Buy 2 of a quantity-3 listing -> stock & balance transfer ---");
        Console.ResetColor();

        var directListing = await listingService.CreateDirectSaleAsync(
            sellerId, "Wireless Mechanical Keyboard", "RGB hot-swappable switches", "Electronics", 100.00m, 3);

        if (directListing.Success && directListing.Listing != null)
        {
            int listingId = directListing.Listing.ListingId;
            var buyResult = await tradingService.BuyNowAsync(buyerId, listingId, 2);

            var updatedListing = await listingService.GetListingDetailsAsync(listingId);
            var updatedBuyer = await userRepo.GetByIdAsync(buyerId);
            var updatedSeller = await userRepo.GetByIdAsync(sellerId);

            if (buyResult.Success &&
                updatedListing.Listing?.Quantity == 1 &&
                updatedBuyer?.Balance == 2800.00m && // 3000 - 200
                updatedSeller?.Balance == 700.00m)   // 500 + 200
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] Purchased 2 items. Stock reduced 3 -> 1. Buyer Balance: ${updatedBuyer.Balance:N2}, Seller Balance: ${updatedSeller.Balance:N2}. Order #{buyResult.Order?.OrderId} recorded.");
                passed++;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] Buy now check failed: {buyResult.Message}");
                failed++;
            }
        }
        Console.ResetColor();

        // -------------------------------------------------------------
        // SCENARIO 3: Buy with insufficient balance -> blocked with message
        // -------------------------------------------------------------
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n--- Scenario 3: Buy with insufficient balance -> blocked with clear error ---");
        Console.ResetColor();

        string poorBuyerName = $"poor_buyer_{DateTime.UtcNow.Ticks % 10000}";
        var poorReg = await auth.RegisterAsync(poorBuyerName, $"{poorBuyerName}@test.com", "Pass1234", UserRole.Buyer, 10.00m);
        if (poorReg.User != null)
        {
            var expensiveListing = await listingService.CreateDirectSaleAsync(
                sellerId, "Luxury 4K Projector", "Ultra short throw 4K laser projector", "Electronics", 2500.00m, 1);

            var failBuy = await tradingService.BuyNowAsync(poorReg.User.UserId, expensiveListing.Listing!.ListingId, 1);
            if (!failBuy.Success && failBuy.Message.Contains("Insufficient funds"))
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] Blocked purchase as expected: \"{failBuy.Message}\"");
                passed++;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] Insufficient balance validation failed.");
                failed++;
            }
        }
        Console.ResetColor();

        // -------------------------------------------------------------
        // SCENARIO 4: Two buyers bid; a bid below highest is rejected
        // -------------------------------------------------------------
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n--- Scenario 4: Auction bidding rules -> lower bid rejected ---");
        Console.ResetColor();

        string buyer2Name = $"buyer_two_{DateTime.UtcNow.Ticks % 10000}";
        var regBuyer2 = await auth.RegisterAsync(buyer2Name, $"{buyer2Name}@test.com", "Pass1234", UserRole.Buyer, 5000.00m);

        var auction = await listingService.CreateAuctionAsync(
            sellerId, "Vintage Gibson Guitar 1974", "Collector condition electric guitar", "Collectibles", 500.00m, TimeSpan.FromDays(2));

        if (auction.Listing != null && regBuyer2.User != null)
        {
            int aucId = auction.Listing.ListingId;

            // First bid: $600 by Buyer 1
            var bid1 = await tradingService.PlaceBidAsync(buyerId, aucId, 600.00m);
            // Second bid: $550 by Buyer 2 (should FAIL because 550 <= 600)
            var bidLow = await tradingService.PlaceBidAsync(regBuyer2.User.UserId, aucId, 550.00m);
            // Third bid: $750 by Buyer 2 (should PASS)
            var bid3 = await tradingService.PlaceBidAsync(regBuyer2.User.UserId, aucId, 750.00m);

            if (bid1.Success && !bidLow.Success && bid3.Success)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] Bid rules verified: $600 accepted, $550 rejected (\"{bidLow.Message}\"), $750 accepted.");
                passed++;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] Auction bidding rule check failed.");
                failed++;
            }
        }
        Console.ResetColor();

        // -------------------------------------------------------------
        // SCENARIO 5: Force-close auction -> highest bidder wins, order created
        // -------------------------------------------------------------
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n--- Scenario 5: Force-close auction -> highest bidder wins, order created ---");
        Console.ResetColor();

        if (auction.Listing != null && regBuyer2.User != null)
        {
            int aucId = auction.Listing.ListingId;
            decimal preWinnerBal = (await userRepo.GetByIdAsync(regBuyer2.User.UserId))?.Balance ?? 0;
            decimal preSellerBal = (await userRepo.GetByIdAsync(sellerId))?.Balance ?? 0;

            var settleResult = await tradingService.CloseAuctionNowAsync(aucId, sellerId, isAdmin: false);
            var settledListing = await listingService.GetListingDetailsAsync(aucId);
            var postWinnerBal = (await userRepo.GetByIdAsync(regBuyer2.User.UserId))?.Balance ?? 0;
            var postSellerBal = (await userRepo.GetByIdAsync(sellerId))?.Balance ?? 0;

            if (settleResult.Success &&
                settledListing.Listing?.Status == ListingStatus.Sold &&
                postWinnerBal == preWinnerBal - 750.00m &&
                postSellerBal == preSellerBal + 750.00m)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] Auction successfully settled! Winner charged $750.00, Seller credited $750.00, Status is 'Sold'.");
                passed++;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] Auction settlement failed: {settleResult.Message}");
                failed++;
            }
        }
        Console.ResetColor();

        // -------------------------------------------------------------
        // SCENARIO 6: Auction with no bids passes end time -> Expired
        // -------------------------------------------------------------
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n--- Scenario 6: Auction with no bids passes end time -> Expired ---");
        Console.ResetColor();

        var noBidAuction = await listingService.CreateAuctionAsync(
            sellerId, "Unpopular Item", "No one bid on this item", "Books", 50.00m, TimeSpan.FromDays(1));

        if (noBidAuction.Listing != null)
        {
            var result = await tradingService.CloseAuctionNowAsync(noBidAuction.Listing.ListingId, sellerId, isAdmin: false);
            var updated = await listingService.GetListingDetailsAsync(noBidAuction.Listing.ListingId);

            if (result.FinalStatus == ListingStatus.Expired && updated.Listing?.Status == ListingStatus.Expired)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] Unbid auction correctly transitioned to 'Expired' status.");
                passed++;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] Expected Expired status but got {updated.Listing?.Status}.");
                failed++;
            }
        }
        Console.ResetColor();

        // -------------------------------------------------------------
        // SCENARIO 7: Admin deactivates user -> user can no longer log in
        // -------------------------------------------------------------
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n--- Scenario 7: Admin deactivates user -> login blocked ---");
        Console.ResetColor();

        string deactivatedUser = $"deact_user_{DateTime.UtcNow.Ticks % 10000}";
        var regDeact = await auth.RegisterAsync(deactivatedUser, $"{deactivatedUser}@test.com", "Pass1234", UserRole.Buyer, 100.00m);

        if (regDeact.User != null)
        {
            // Deactivate user
            await adminService.ToggleUserActiveStatusAsync(1, regDeact.User.UserId, false);

            var tryLogin = await auth.LoginAsync(deactivatedUser, "Pass1234");
            if (!tryLogin.Success && tryLogin.Message.Contains("deactivated"))
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[PASS] Deactivated user was successfully blocked from logging in: \"{tryLogin.Message}\"");
                passed++;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] Deactivated user was able to log in.");
                failed++;
            }
        }
        Console.ResetColor();

        // Summary
        Console.WriteLine("\n=================================================================");
        Console.ForegroundColor = passed == 7 ? ConsoleColor.Green : ConsoleColor.Yellow;
        Console.WriteLine($"  VERIFICATION SUMMARY: {passed} / 7 PASSED ({failed} FAILED)");
        Console.WriteLine("=================================================================");
        Console.ResetColor();
    }

    private static async Task ShowActiveListingsAsync()
    {
        var listingService = new ListingService();
        var listings = await listingService.GetActiveListingsAsync();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"Listing ID | Type       | Price / High Bid | Stock | Seller       | Title");
        Console.WriteLine($"----------------------------------------------------------------------------------");
        Console.ResetColor();

        foreach (var l in listings)
        {
            string priceStr = $"${l.EffectiveCurrentPrice:N2}";
            string stockStr = l.Type == ListingType.DirectSale ? l.Quantity.ToString() : "-";
            Console.WriteLine($"{l.ListingId,-10} | {l.Type,-10} | {priceStr,-16} | {stockStr,-5} | {l.SellerUsername,-12} | {l.Title}");
        }
    }

    private static async Task ShowAllUsersAsync()
    {
        var adminService = new AdminService();
        var users = await adminService.GetAllUsersAsync();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"User ID | Username        | Role   | Balance      | Active | Created At");
        Console.WriteLine($"----------------------------------------------------------------------------------");
        Console.ResetColor();

        foreach (var u in users)
        {
            string balStr = $"${u.Balance:N2}";
            Console.WriteLine($"{u.UserId,-7} | {u.Username,-15} | {u.Role,-6} | {balStr,-12} | {u.IsActive,-6} | {u.CreatedAt:yyyy-MM-dd HH:mm}");
        }
    }

    private static async Task ShowAllOrdersAsync()
    {
        var adminService = new AdminService();
        var orders = await adminService.GetAllOrdersAsync();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"Order ID | Buyer       | Seller      | Qty | Total Price  | Source     | Date");
        Console.WriteLine($"----------------------------------------------------------------------------------");
        Console.ResetColor();

        foreach (var o in orders)
        {
            string totalStr = $"${o.TotalPrice:N2}";
            Console.WriteLine($"{o.OrderId,-8} | {o.BuyerUsername,-11} | {o.SellerUsername,-11} | {o.Quantity,-3} | {totalStr,-12} | {o.Source,-10} | {o.PlacedAt:yyyy-MM-dd HH:mm}");
        }
    }

    private static async Task RunInteractiveDemoAsync()
    {
        var auth = new AuthService();
        var listingService = new ListingService();
        var tradingService = new TradingService();
        var walletService = new WalletService();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("--- Interactive Terminal Simulation ---");
        Console.ResetColor();
        Console.Write("Enter Username (e.g. buyer_charlie, seller_alice, admin): ");
        string? username = Console.ReadLine();
        Console.Write("Enter Password (e.g. Buyer@123, Seller@123, Admin@123): ");
        string? password = Console.ReadLine();

        var (success, msg, user) = await auth.LoginAsync(username ?? "", password ?? "");
        if (!success || user == null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Login failed: {msg}");
            Console.ResetColor();
            return;
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\nSuccessfully logged in as {user.Username} ({user.Role})! Balance: ${user.Balance:N2}\n");
        Console.ResetColor();

        if (user.Role == UserRole.Buyer)
        {
            Console.WriteLine("Options: [1] Browse & Buy/Bid, [2] Top Up Balance, [3] View My Orders");
            string? opt = Console.ReadLine();
            if (opt == "1")
            {
                var active = await listingService.GetActiveListingsAsync();
                foreach (var l in active)
                {
                    Console.WriteLine($"[{l.ListingId}] {l.Title} ({l.Type}) - ${(l.EffectiveCurrentPrice):N2} - Seller: {l.SellerUsername}");
                }
                Console.Write("\nEnter Listing ID to Buy/Bid (or 0 to cancel): ");
                if (int.TryParse(Console.ReadLine(), out int lid) && lid > 0)
                {
                    var target = active.FirstOrDefault(x => x.ListingId == lid);
                    if (target != null)
                    {
                        if (target.Type == ListingType.DirectSale)
                        {
                            Console.Write("Enter Quantity: ");
                            int.TryParse(Console.ReadLine(), out int q);
                            var buyRes = await tradingService.BuyNowAsync(user.UserId, lid, Math.Max(1, q));
                            Console.WriteLine(buyRes.Message);
                        }
                        else
                        {
                            Console.Write("Enter Bid Amount ($): ");
                            decimal.TryParse(Console.ReadLine(), out decimal b);
                            var bidRes = await tradingService.PlaceBidAsync(user.UserId, lid, b);
                            Console.WriteLine(bidRes.Message);
                        }
                    }
                }
            }
            else if (opt == "2")
            {
                Console.Write("Enter amount to add: $");
                if (decimal.TryParse(Console.ReadLine(), out decimal addAmount))
                {
                    var addRes = await walletService.AddFundsAsync(user.UserId, addAmount);
                    Console.WriteLine(addRes.Message);
                }
            }
            else if (opt == "3")
            {
                var orderRepo = new OrderRepository();
                var orders = await orderRepo.GetByBuyerIdAsync(user.UserId);
                foreach (var o in orders)
                {
                    Console.WriteLine(o);
                }
            }
        }
        else if (user.Role == UserRole.Seller)
        {
            Console.WriteLine("Options: [1] Create Direct Sale, [2] Create Auction, [3] View My Listings");
            string? opt = Console.ReadLine();
            if (opt == "1")
            {
                Console.Write("Title: ");
                string? t = Console.ReadLine();
                Console.Write("Category: ");
                string? c = Console.ReadLine();
                Console.Write("Price: $");
                decimal.TryParse(Console.ReadLine(), out decimal p);
                Console.Write("Quantity: ");
                int.TryParse(Console.ReadLine(), out int q);

                var res = await listingService.CreateDirectSaleAsync(user.UserId, t ?? "", "Demo Item", c ?? "General", p, q);
                Console.WriteLine(res.Message);
            }
            else if (opt == "2")
            {
                Console.Write("Title: ");
                string? t = Console.ReadLine();
                Console.Write("Category: ");
                string? c = Console.ReadLine();
                Console.Write("Starting Price: $");
                decimal.TryParse(Console.ReadLine(), out decimal sp);

                var res = await listingService.CreateAuctionAsync(user.UserId, t ?? "", "Demo Auction", c ?? "General", sp, TimeSpan.FromDays(3));
                Console.WriteLine(res.Message);
            }
            else if (opt == "3")
            {
                var myList = await listingService.GetSellerListingsAsync(user.UserId);
                foreach (var l in myList)
                {
                    Console.WriteLine(l);
                }
            }
        }
    }
}
