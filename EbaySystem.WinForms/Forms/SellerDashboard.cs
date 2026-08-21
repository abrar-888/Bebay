using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class SellerDashboard : Form
{
    private readonly AuthService _authService;
    private readonly ListingService _listingService;
    private readonly TradingService _tradingService;

    private Label lblWelcome = null!;
    private Label lblEarnings = null!;
    private TabControl tabControl = null!;

    // My Listings Tab
    private DataGridView dgvMyListings = null!;
    private List<Listing> _sellerListings = new();

    // Sales Tab
    private DataGridView dgvSales = null!;

    public SellerDashboard(
        AuthService authService,
        ListingService listingService,
        TradingService tradingService)
    {
        _authService = authService;
        _listingService = listingService;
        _tradingService = tradingService;

        InitializeCustomComponents();
        this.Load += async (s, e) => await RefreshDataAsync();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "eBay Marketplace - Seller Portal";
        this.Size = new Size(1000, 680);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(245, 247, 250);

        // Header
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            BackColor = Color.FromArgb(25, 135, 84), // Emerald green seller theme
            Padding = new Padding(20, 10, 20, 10)
        };

        lblWelcome = new Label
        {
            Text = $"Seller Portal - {_authService.CurrentUser?.Username ?? "Seller"}",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 20)
        };

        lblEarnings = new Label
        {
            Text = $"Balance: ${_authService.CurrentUser?.Balance ?? 0:N2}",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(255, 243, 205),
            AutoSize = true,
            Location = new Point(580, 24)
        };

        var btnRefresh = new Button
        {
            Text = "Refresh",
            Location = new Point(810, 20),
            Size = new Size(80, 32),
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += async (s, e) => await RefreshDataAsync();

        var btnLogout = new Button
        {
            Text = "Logout",
            Location = new Point(900, 20),
            Size = new Size(70, 32),
            BackColor = Color.FromArgb(220, 53, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnLogout.FlatAppearance.BorderSize = 0;
        btnLogout.Click += (s, e) => this.Close();

        pnlHeader.Controls.Add(lblWelcome);
        pnlHeader.Controls.Add(lblEarnings);
        pnlHeader.Controls.Add(btnRefresh);
        pnlHeader.Controls.Add(btnLogout);

        tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10f),
            Padding = new Point(15, 8)
        };

        BuildMyListingsTab();
        BuildSalesTab();

        this.Controls.Add(tabControl);
        this.Controls.Add(pnlHeader);
    }

    private void BuildMyListingsTab()
    {
        var tabListings = new TabPage("My Listings");

        var pnlActions = new Panel
        {
            Dock = DockStyle.Top,
            Height = 55,
            BackColor = Color.White,
            Padding = new Padding(15, 10, 15, 10)
        };

        var btnNewListing = new Button
        {
            Text = "+ New Listing",
            Location = new Point(15, 10),
            Size = new Size(130, 35),
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnNewListing.FlatAppearance.BorderSize = 0;
        btnNewListing.Click += async (s, e) => await OpenNewListingAsync();

        var btnViewBids = new Button
        {
            Text = "View Details & Bids",
            Location = new Point(160, 10),
            Size = new Size(160, 35),
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f),
            Cursor = Cursors.Hand
        };
        btnViewBids.FlatAppearance.BorderSize = 0;
        btnViewBids.Click += (s, e) => OpenListingDetails();

        var btnCloseAuction = new Button
        {
            Text = "Close Auction Early",
            Location = new Point(335, 10),
            Size = new Size(160, 35),
            BackColor = Color.FromArgb(253, 126, 20),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnCloseAuction.FlatAppearance.BorderSize = 0;
        btnCloseAuction.Click += async (s, e) => await HandleCloseAuctionEarlyAsync();

        var btnCancel = new Button
        {
            Text = "Cancel Listing",
            Location = new Point(510, 10),
            Size = new Size(130, 35),
            BackColor = Color.FromArgb(220, 53, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f),
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.Click += async (s, e) => await HandleCancelListingAsync();

        pnlActions.Controls.Add(btnNewListing);
        pnlActions.Controls.Add(btnViewBids);
        pnlActions.Controls.Add(btnCloseAuction);
        pnlActions.Controls.Add(btnCancel);

        dgvMyListings = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        tabListings.Controls.Add(dgvMyListings);
        tabListings.Controls.Add(pnlActions);
        tabControl.TabPages.Add(tabListings);
    }

    private void BuildSalesTab()
    {
        var tabSales = new TabPage("Sales & Orders");

        dgvSales = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        tabSales.Controls.Add(dgvSales);
        tabControl.TabPages.Add(tabSales);
    }

    private async Task RefreshDataAsync()
    {
        if (_authService.CurrentUser == null) return;

        await _authService.RefreshCurrentUserAsync();
        lblEarnings.Text = $"Balance: ${_authService.CurrentUser.Balance:N2}";

        // Auto settle any expired auctions
        await _tradingService.SettleAuctionsAsync();

        _sellerListings = await _listingService.GetSellerListingsAsync(_authService.CurrentUser.UserId);

        dgvMyListings.DataSource = _sellerListings.Select(l => new
        {
            l.ListingId,
            l.Title,
            l.Category,
            l.Type,
            l.Status,
            Price = $"${l.Price:N2}",
            HighBid = l.Type == ListingType.Auction ? (l.CurrentHighestBid.HasValue ? $"${l.CurrentHighestBid.Value:N2}" : "No Bids") : "-",
            Bids = l.Type == ListingType.Auction ? l.BidCount.ToString() : "-",
            Quantity = l.Type == ListingType.DirectSale ? l.Quantity.ToString() : "1",
            EndsAt = l.EndsAt.HasValue ? l.EndsAt.Value.ToString("yyyy-MM-dd HH:mm") : "N/A"
        }).ToList();

        var orderRepo = new Core.Data.OrderRepository();
        var sales = await orderRepo.GetBySellerIdAsync(_authService.CurrentUser.UserId);

        dgvSales.DataSource = sales.Select(s => new
        {
            s.OrderId,
            s.ListingTitle,
            Buyer = s.BuyerUsername,
            UnitPrice = $"${s.UnitPrice:N2}",
            s.Quantity,
            TotalRevenue = $"${s.TotalPrice:N2}",
            s.Source,
            SoldAt = s.PlacedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();
    }

    private Listing? GetSelectedListing()
    {
        if (dgvMyListings.SelectedRows.Count == 0)
        {
            MessageBox.Show("Please select a listing first.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        int listingId = (int)dgvMyListings.SelectedRows[0].Cells["ListingId"].Value;
        return _sellerListings.FirstOrDefault(l => l.ListingId == listingId);
    }

    private async Task OpenNewListingAsync()
    {
        var listingForm = new ListingForm(_authService, _listingService);
        if (listingForm.ShowDialog() == DialogResult.OK)
        {
            await RefreshDataAsync();
        }
    }

    private void OpenListingDetails()
    {
        var listing = GetSelectedListing();
        if (listing == null) return;

        var details = new ListingDetailsForm(listing.ListingId, _listingService);
        details.ShowDialog();
    }

    private async Task HandleCloseAuctionEarlyAsync()
    {
        var listing = GetSelectedListing();
        if (listing == null) return;

        if (listing.Type != ListingType.Auction)
        {
            MessageBox.Show("This action is only applicable to active Auctions.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (listing.Status != ListingStatus.Active)
        {
            MessageBox.Show($"Cannot settle auction with status '{listing.Status}'.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Are you sure you want to end auction '{listing.Title}' early and settle with the highest bidder?",
            "Confirm Auction Settlement",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        var (success, message, finalStatus) = await _tradingService.CloseAuctionNowAsync(
            listing.ListingId,
            _authService.CurrentUser!.UserId,
            isAdmin: false);

        MessageBox.Show(message, success ? "Settlement Result" : "Notice", MessageBoxButtons.OK, success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        await RefreshDataAsync();
    }

    private async Task HandleCancelListingAsync()
    {
        var listing = GetSelectedListing();
        if (listing == null) return;

        var confirm = MessageBox.Show(
            $"Are you sure you want to cancel listing #{listing.ListingId} ('{listing.Title}')?",
            "Confirm Cancellation",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes) return;

        var (success, message) = await _listingService.CancelListingAsync(_authService.CurrentUser!.UserId, listing.ListingId);
        if (!success)
        {
            MessageBox.Show(message, "Action Prohibited", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        MessageBox.Show(message, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
        await RefreshDataAsync();
    }
}
