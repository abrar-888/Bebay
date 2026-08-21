using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class BuyerDashboard : Form
{
    private readonly AuthService _authService;
    private readonly ListingService _listingService;
    private readonly TradingService _tradingService;
    private readonly WalletService _walletService;

    private Label lblWelcome = null!;
    private Label lblBalance = null!;
    private TabControl tabControl = null!;

    // Browse Tab
    private TextBox txtSearchKeyword = null!;
    private ComboBox cmbCategoryFilter = null!;
    private ComboBox cmbTypeFilter = null!;
    private DataGridView dgvBrowse = null!;
    private List<Listing> _currentBrowseListings = new();

    // My Bids Tab
    private DataGridView dgvMyBids = null!;

    // My Orders Tab
    private DataGridView dgvMyOrders = null!;

    // Wallet Tab
    private Label lblWalletBalance = null!;

    public BuyerDashboard(
        AuthService authService,
        ListingService listingService,
        TradingService tradingService,
        WalletService walletService)
    {
        _authService = authService;
        _listingService = listingService;
        _tradingService = tradingService;
        _walletService = walletService;

        InitializeCustomComponents();
        this.Load += async (s, e) => await RefreshAllDataAsync();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "eBay Marketplace - Buyer Portal";
        this.Size = new Size(1000, 680);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(245, 247, 250);

        // Header Panel
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            BackColor = Color.FromArgb(13, 110, 253),
            Padding = new Padding(20, 10, 20, 10)
        };

        lblWelcome = new Label
        {
            Text = $"Welcome, {_authService.CurrentUser?.Username ?? "Buyer"}!",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 20)
        };

        lblBalance = new Label
        {
            Text = $"Wallet: ${_authService.CurrentUser?.Balance ?? 0:N2}",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Color.FromArgb(255, 243, 205),
            AutoSize = true,
            Location = new Point(550, 24)
        };

        var btnAddFundsHeader = new Button
        {
            Text = "+ Top Up",
            Location = new Point(730, 20),
            Size = new Size(90, 32),
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnAddFundsHeader.FlatAppearance.BorderSize = 0;
        btnAddFundsHeader.Click += (s, e) => OpenAddFunds();

        var btnRefresh = new Button
        {
            Text = "Refresh",
            Location = new Point(830, 20),
            Size = new Size(70, 32),
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += async (s, e) => await RefreshAllDataAsync();

        var btnLogout = new Button
        {
            Text = "Logout",
            Location = new Point(910, 20),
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
        pnlHeader.Controls.Add(lblBalance);
        pnlHeader.Controls.Add(btnAddFundsHeader);
        pnlHeader.Controls.Add(btnRefresh);
        pnlHeader.Controls.Add(btnLogout);

        // Tab Control
        tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10f),
            Padding = new Point(15, 8)
        };

        BuildBrowseTab();
        BuildMyBidsTab();
        BuildMyOrdersTab();
        BuildWalletTab();

        this.Controls.Add(tabControl);
        this.Controls.Add(pnlHeader);
    }

    private void BuildBrowseTab()
    {
        var tabBrowse = new TabPage("Browse Marketplace");

        var pnlFilter = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.White,
            Padding = new Padding(15, 12, 15, 10)
        };

        var lblSearch = new Label { Text = "Search:", Location = new Point(15, 18), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        txtSearchKeyword = new TextBox { Location = new Point(70, 15), Width = 180, Font = new Font("Segoe UI", 9.5f) };

        var lblCat = new Label { Text = "Category:", Location = new Point(270, 18), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        cmbCategoryFilter = new ComboBox { Location = new Point(340, 15), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };
        cmbCategoryFilter.Items.AddRange(new object[] { "All Categories", "Electronics", "Watches", "Books", "Gaming", "Home", "Fashion", "Collectibles", "Vehicles" });
        cmbCategoryFilter.SelectedIndex = 0;

        var lblType = new Label { Text = "Type:", Location = new Point(500, 18), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        cmbTypeFilter = new ComboBox { Location = new Point(545, 15), Width = 110, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };
        cmbTypeFilter.Items.AddRange(new object[] { "All Types", "DirectSale", "Auction" });
        cmbTypeFilter.SelectedIndex = 0;

        var btnSearch = new Button
        {
            Text = "Filter",
            Location = new Point(670, 13),
            Size = new Size(70, 30),
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSearch.FlatAppearance.BorderSize = 0;
        btnSearch.Click += async (s, e) => await SearchBrowseListingsAsync();

        var btnReset = new Button
        {
            Text = "Reset",
            Location = new Point(750, 13),
            Size = new Size(70, 30),
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f),
            Cursor = Cursors.Hand
        };
        btnReset.FlatAppearance.BorderSize = 0;
        btnReset.Click += async (s, e) =>
        {
            txtSearchKeyword.Text = "";
            cmbCategoryFilter.SelectedIndex = 0;
            cmbTypeFilter.SelectedIndex = 0;
            await SearchBrowseListingsAsync();
        };

        pnlFilter.Controls.Add(lblSearch);
        pnlFilter.Controls.Add(txtSearchKeyword);
        pnlFilter.Controls.Add(lblCat);
        pnlFilter.Controls.Add(cmbCategoryFilter);
        pnlFilter.Controls.Add(lblType);
        pnlFilter.Controls.Add(cmbTypeFilter);
        pnlFilter.Controls.Add(btnSearch);
        pnlFilter.Controls.Add(btnReset);

        dgvBrowse = new DataGridView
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

        var pnlActions = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 55,
            BackColor = Color.White,
            Padding = new Padding(15, 10, 15, 10)
        };

        var btnBuyNow = new Button
        {
            Text = "Buy Now",
            Location = new Point(15, 10),
            Size = new Size(130, 35),
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnBuyNow.FlatAppearance.BorderSize = 0;
        btnBuyNow.Click += async (s, e) => await OpenBuyNowAsync();

        var btnPlaceBid = new Button
        {
            Text = "Place Bid",
            Location = new Point(160, 10),
            Size = new Size(130, 35),
            BackColor = Color.FromArgb(253, 126, 20),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnPlaceBid.FlatAppearance.BorderSize = 0;
        btnPlaceBid.Click += async (s, e) => await OpenPlaceBidAsync();

        var btnDetails = new Button
        {
            Text = "View Details & Bids",
            Location = new Point(305, 10),
            Size = new Size(160, 35),
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f),
            Cursor = Cursors.Hand
        };
        btnDetails.FlatAppearance.BorderSize = 0;
        btnDetails.Click += (s, e) => OpenListingDetails();

        pnlActions.Controls.Add(btnBuyNow);
        pnlActions.Controls.Add(btnPlaceBid);
        pnlActions.Controls.Add(btnDetails);

        tabBrowse.Controls.Add(dgvBrowse);
        tabBrowse.Controls.Add(pnlActions);
        tabBrowse.Controls.Add(pnlFilter);

        tabControl.TabPages.Add(tabBrowse);
    }

    private void BuildMyBidsTab()
    {
        var tabBids = new TabPage("My Bids");

        dgvMyBids = new DataGridView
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

        tabBids.Controls.Add(dgvMyBids);
        tabControl.TabPages.Add(tabBids);
    }

    private void BuildMyOrdersTab()
    {
        var tabOrders = new TabPage("My Orders");

        dgvMyOrders = new DataGridView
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

        tabOrders.Controls.Add(dgvMyOrders);
        tabControl.TabPages.Add(tabOrders);
    }

    private void BuildWalletTab()
    {
        var tabWallet = new TabPage("Wallet");

        var pnlWallet = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(30)
        };

        lblWalletBalance = new Label
        {
            Text = $"Available Balance: ${_authService.CurrentUser?.Balance ?? 0:N2}",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 135, 84),
            Location = new Point(30, 40),
            AutoSize = true
        };

        var lblWalletDesc = new Label
        {
            Text = "Your wallet balance is used for instant Buy Now purchases and Auction bids.\nFunds are securely escrowed and transferred upon transaction completion.",
            Font = new Font("Segoe UI", 10.5f),
            ForeColor = Color.DimGray,
            Location = new Point(30, 85),
            AutoSize = true
        };

        var btnTopUp = new Button
        {
            Text = "Deposit Funds",
            Location = new Point(30, 145),
            Size = new Size(160, 42),
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnTopUp.FlatAppearance.BorderSize = 0;
        btnTopUp.Click += (s, e) => OpenAddFunds();

        pnlWallet.Controls.Add(lblWalletBalance);
        pnlWallet.Controls.Add(lblWalletDesc);
        pnlWallet.Controls.Add(btnTopUp);

        tabWallet.Controls.Add(pnlWallet);
        tabControl.TabPages.Add(tabWallet);
    }

    private async Task RefreshAllDataAsync()
    {
        await _authService.RefreshCurrentUserAsync();
        lblBalance.Text = $"Wallet: ${_authService.CurrentUser?.Balance ?? 0:N2}";
        lblWalletBalance.Text = $"Available Balance: ${_authService.CurrentUser?.Balance ?? 0:N2}";

        await SearchBrowseListingsAsync();
        await LoadMyBidsAsync();
        await LoadMyOrdersAsync();
    }

    private async Task SearchBrowseListingsAsync()
    {
        string? keyword = string.IsNullOrWhiteSpace(txtSearchKeyword.Text) ? null : txtSearchKeyword.Text.Trim();
        string? category = cmbCategoryFilter.SelectedItem?.ToString();
        ListingType? type = null;
        if (cmbTypeFilter.SelectedItem?.ToString() == "DirectSale") type = ListingType.DirectSale;
        if (cmbTypeFilter.SelectedItem?.ToString() == "Auction") type = ListingType.Auction;

        _currentBrowseListings = await _listingService.SearchListingsAsync(keyword, category, type, null, null);

        dgvBrowse.DataSource = _currentBrowseListings.Select(l => new
        {
            l.ListingId,
            l.Title,
            l.Category,
            l.Type,
            CurrentPrice = $"${l.EffectiveCurrentPrice:N2}",
            Stock = l.Type == ListingType.DirectSale ? l.Quantity.ToString() : "-",
            HighBidder = l.Type == ListingType.Auction ? (l.LeadingBidderUsername ?? "None") : "-",
            Bids = l.Type == ListingType.Auction ? l.BidCount.ToString() : "-",
            EndsAt = l.EndsAt.HasValue ? l.EndsAt.Value.ToString("yyyy-MM-dd HH:mm") : "N/A",
            Seller = l.SellerUsername
        }).ToList();
    }

    private async Task LoadMyBidsAsync()
    {
        if (_authService.CurrentUser == null) return;
        var bidRepo = new Core.Data.BidRepository();
        var bids = await bidRepo.GetByBidderIdAsync(_authService.CurrentUser.UserId);

        dgvMyBids.DataSource = bids.Select(b => new
        {
            b.BidId,
            b.ListingId,
            b.ListingTitle,
            BidAmount = $"${b.Amount:N2}",
            PlacedAt = b.PlacedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();
    }

    private async Task LoadMyOrdersAsync()
    {
        if (_authService.CurrentUser == null) return;
        var orderRepo = new Core.Data.OrderRepository();
        var orders = await orderRepo.GetByBuyerIdAsync(_authService.CurrentUser.UserId);

        dgvMyOrders.DataSource = orders.Select(o => new
        {
            o.OrderId,
            o.ListingTitle,
            Seller = o.SellerUsername,
            UnitPrice = $"${o.UnitPrice:N2}",
            o.Quantity,
            TotalPrice = $"${o.TotalPrice:N2}",
            o.Source,
            PlacedAt = o.PlacedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();
    }

    private Listing? GetSelectedListing()
    {
        if (dgvBrowse.SelectedRows.Count == 0)
        {
            MessageBox.Show("Please select a listing first.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return null;
        }

        int listingId = (int)dgvBrowse.SelectedRows[0].Cells["ListingId"].Value;
        return _currentBrowseListings.FirstOrDefault(l => l.ListingId == listingId);
    }

    private async Task OpenBuyNowAsync()
    {
        var listing = GetSelectedListing();
        if (listing == null) return;

        if (listing.Type != ListingType.DirectSale)
        {
            MessageBox.Show("This item is an Auction. Please use the 'Place Bid' button.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var buyForm = new BuyNowForm(listing, _authService, _tradingService);
        if (buyForm.ShowDialog() == DialogResult.OK)
        {
            await RefreshAllDataAsync();
        }
    }

    private async Task OpenPlaceBidAsync()
    {
        var listing = GetSelectedListing();
        if (listing == null) return;

        if (listing.Type != ListingType.Auction)
        {
            MessageBox.Show("This item is a Direct Sale item. Please use the 'Buy Now' button.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var bidForm = new PlaceBidForm(listing, _authService, _tradingService);
        if (bidForm.ShowDialog() == DialogResult.OK)
        {
            await RefreshAllDataAsync();
        }
    }

    private void OpenListingDetails()
    {
        var listing = GetSelectedListing();
        if (listing == null) return;

        var detailsForm = new ListingDetailsForm(listing.ListingId, _listingService);
        detailsForm.ShowDialog();
    }

    private void OpenAddFunds()
    {
        var fundsForm = new AddFundsForm(_authService, _walletService);
        if (fundsForm.ShowDialog() == DialogResult.OK)
        {
            RefreshAllDataAsync();
        }
    }
}
