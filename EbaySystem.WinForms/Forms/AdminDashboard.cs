using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class AdminDashboard : Form
{
    private readonly AuthService _authService;
    private readonly AdminService _adminService;
    private readonly ListingService _listingService;
    private readonly TradingService _tradingService;

    private TabControl tabControl = null!;

    // Users Tab
    private DataGridView dgvUsers = null!;
    private List<User> _userList = new();

    // Listings Tab
    private DataGridView dgvListings = null!;
    private List<Listing> _listingList = new();

    // Orders Tab
    private DataGridView dgvOrders = null!;

    public AdminDashboard(
        AuthService authService,
        AdminService adminService,
        ListingService listingService,
        TradingService tradingService)
    {
        _authService = authService;
        _adminService = adminService;
        _listingService = listingService;
        _tradingService = tradingService;

        InitializeCustomComponents();
        this.Load += async (s, e) => await RefreshAllDataAsync();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "eBay Marketplace - System Administration Dashboard";
        this.Size = new Size(1060, 720);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(245, 247, 250);

        // Header
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            BackColor = Color.FromArgb(33, 37, 41), // Dark admin theme
            Padding = new Padding(20, 10, 20, 10)
        };

        var lblWelcome = new Label
        {
            Text = $"Admin Dashboard - Logged in as: {_authService.CurrentUser?.Username ?? "Admin"}",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 20)
        };

        var btnSettleAll = new Button
        {
            Text = "Auto-Settle Auctions",
            Location = new Point(690, 20),
            Size = new Size(145, 32),
            BackColor = Color.FromArgb(253, 126, 20),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSettleAll.FlatAppearance.BorderSize = 0;
        btnSettleAll.Click += async (s, e) =>
        {
            var (settled, expired) = await _tradingService.SettleAuctionsAsync();
            MessageBox.Show($"Auction settlement complete.\nSettled/Sold: {settled}\nExpired: {expired}", "Settlement Summary", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshAllDataAsync();
        };

        var btnRefresh = new Button
        {
            Text = "Refresh",
            Location = new Point(850, 20),
            Size = new Size(80, 32),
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
            Location = new Point(940, 20),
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
        pnlHeader.Controls.Add(btnSettleAll);
        pnlHeader.Controls.Add(btnRefresh);
        pnlHeader.Controls.Add(btnLogout);

        tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10f),
            Padding = new Point(15, 8)
        };

        BuildUsersTab();
        BuildListingsTab();
        BuildOrdersTab();

        this.Controls.Add(tabControl);
        this.Controls.Add(pnlHeader);
    }

    private void BuildUsersTab()
    {
        var tabUsers = new TabPage("Users Management");

        var pnlActions = new Panel
        {
            Dock = DockStyle.Top,
            Height = 55,
            BackColor = Color.White,
            Padding = new Padding(15, 10, 15, 10)
        };

        var btnEditUser = new Button
        {
            Text = "Edit / Manage User",
            Location = new Point(15, 10),
            Size = new Size(150, 35),
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnEditUser.FlatAppearance.BorderSize = 0;
        btnEditUser.Click += async (s, e) => await OpenEditUserAsync();

        var btnToggleActive = new Button
        {
            Text = "Toggle Active Status",
            Location = new Point(175, 10),
            Size = new Size(160, 35),
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f),
            Cursor = Cursors.Hand
        };
        btnToggleActive.FlatAppearance.BorderSize = 0;
        btnToggleActive.Click += async (s, e) => await HandleToggleActiveUserAsync();

        pnlActions.Controls.Add(btnEditUser);
        pnlActions.Controls.Add(btnToggleActive);

        dgvUsers = new DataGridView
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

        tabUsers.Controls.Add(dgvUsers);
        tabUsers.Controls.Add(pnlActions);
        tabControl.TabPages.Add(tabUsers);
    }

    private void BuildListingsTab()
    {
        var tabListings = new TabPage("Listings Management");

        var pnlActions = new Panel
        {
            Dock = DockStyle.Top,
            Height = 55,
            BackColor = Color.White,
            Padding = new Padding(15, 10, 15, 10)
        };

        var btnInspect = new Button
        {
            Text = "Inspect Listing & Bids",
            Location = new Point(15, 10),
            Size = new Size(160, 35),
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f),
            Cursor = Cursors.Hand
        };
        btnInspect.FlatAppearance.BorderSize = 0;
        btnInspect.Click += (s, e) => OpenInspectListing();

        var btnForceSettle = new Button
        {
            Text = "Force Settle Auction",
            Location = new Point(185, 10),
            Size = new Size(160, 35),
            BackColor = Color.FromArgb(253, 126, 20),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnForceSettle.FlatAppearance.BorderSize = 0;
        btnForceSettle.Click += async (s, e) => await HandleAdminForceSettleAsync();

        var btnRemoveListing = new Button
        {
            Text = "Remove / Cancel Listing",
            Location = new Point(355, 10),
            Size = new Size(170, 35),
            BackColor = Color.FromArgb(220, 53, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f),
            Cursor = Cursors.Hand
        };
        btnRemoveListing.FlatAppearance.BorderSize = 0;
        btnRemoveListing.Click += async (s, e) => await HandleAdminRemoveListingAsync();

        pnlActions.Controls.Add(btnInspect);
        pnlActions.Controls.Add(btnForceSettle);
        pnlActions.Controls.Add(btnRemoveListing);

        dgvListings = new DataGridView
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

        tabListings.Controls.Add(dgvListings);
        tabListings.Controls.Add(pnlActions);
        tabControl.TabPages.Add(tabListings);
    }

    private void BuildOrdersTab()
    {
        var tabOrders = new TabPage("Platform Orders");

        dgvOrders = new DataGridView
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

        tabOrders.Controls.Add(dgvOrders);
        tabControl.TabPages.Add(tabOrders);
    }

    private async Task RefreshAllDataAsync()
    {
        await LoadUsersAsync();
        await LoadListingsAsync();
        await LoadOrdersAsync();
    }

    private async Task LoadUsersAsync()
    {
        _userList = await _adminService.GetAllUsersAsync();
        dgvUsers.DataSource = _userList.Select(u => new
        {
            u.UserId,
            u.Username,
            u.Email,
            u.Role,
            Balance = $"${u.Balance:N2}",
            u.IsActive,
            Registered = u.CreatedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();
    }

    private async Task LoadListingsAsync()
    {
        _listingList = await _adminService.GetAllListingsAsync();
        dgvListings.DataSource = _listingList.Select(l => new
        {
            l.ListingId,
            l.Title,
            l.Category,
            l.Type,
            l.Status,
            Price = $"${l.Price:N2}",
            HighBid = l.Type == ListingType.Auction ? (l.CurrentHighestBid.HasValue ? $"${l.CurrentHighestBid.Value:N2}" : "No Bids") : "-",
            Bids = l.Type == ListingType.Auction ? l.BidCount.ToString() : "-",
            l.Quantity,
            Seller = l.SellerUsername,
            EndsAt = l.EndsAt.HasValue ? l.EndsAt.Value.ToString("yyyy-MM-dd HH:mm") : "N/A"
        }).ToList();
    }

    private async Task LoadOrdersAsync()
    {
        var orders = await _adminService.GetAllOrdersAsync();
        dgvOrders.DataSource = orders.Select(o => new
        {
            o.OrderId,
            o.ListingTitle,
            Buyer = o.BuyerUsername,
            Seller = o.SellerUsername,
            UnitPrice = $"${o.UnitPrice:N2}",
            o.Quantity,
            Total = $"${o.TotalPrice:N2}",
            o.Source,
            Date = o.PlacedAt.ToString("yyyy-MM-dd HH:mm")
        }).ToList();
    }

    private async Task OpenEditUserAsync()
    {
        if (dgvUsers.SelectedRows.Count == 0)
        {
            MessageBox.Show("Please select a user to edit.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int userId = (int)dgvUsers.SelectedRows[0].Cells["UserId"].Value;
        var user = _userList.FirstOrDefault(u => u.UserId == userId);
        if (user == null) return;

        var editForm = new UserEditForm(user, _authService, _adminService);
        if (editForm.ShowDialog() == DialogResult.OK)
        {
            await RefreshAllDataAsync();
        }
    }

    private async Task HandleToggleActiveUserAsync()
    {
        if (dgvUsers.SelectedRows.Count == 0) return;
        int userId = (int)dgvUsers.SelectedRows[0].Cells["UserId"].Value;
        var user = _userList.FirstOrDefault(u => u.UserId == userId);
        if (user == null) return;

        bool newStatus = !user.IsActive;
        var (success, message) = await _adminService.ToggleUserActiveStatusAsync(_authService.CurrentUser!.UserId, userId, newStatus);
        if (success)
        {
            MessageBox.Show(message, "Status Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshAllDataAsync();
        }
        else
        {
            MessageBox.Show(message, "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenInspectListing()
    {
        if (dgvListings.SelectedRows.Count == 0)
        {
            MessageBox.Show("Please select a listing first.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        int listingId = (int)dgvListings.SelectedRows[0].Cells["ListingId"].Value;
        var detailsForm = new ListingDetailsForm(listingId, _listingService);
        detailsForm.ShowDialog();
    }

    private async Task HandleAdminForceSettleAsync()
    {
        if (dgvListings.SelectedRows.Count == 0) return;
        int listingId = (int)dgvListings.SelectedRows[0].Cells["ListingId"].Value;
        var listing = _listingList.FirstOrDefault(l => l.ListingId == listingId);
        if (listing == null) return;

        if (listing.Type != ListingType.Auction)
        {
            MessageBox.Show("This action is only available for active auctions.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            $"Force settle auction #{listing.ListingId} ('{listing.Title}') with the highest bidder?",
            "Admin Settle Auction",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        var (success, message, finalStatus) = await _tradingService.CloseAuctionNowAsync(listingId, _authService.CurrentUser!.UserId, isAdmin: true);
        MessageBox.Show(message, "Settlement Result", MessageBoxButtons.OK, success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        await RefreshAllDataAsync();
    }

    private async Task HandleAdminRemoveListingAsync()
    {
        if (dgvListings.SelectedRows.Count == 0) return;
        int listingId = (int)dgvListings.SelectedRows[0].Cells["ListingId"].Value;

        var confirm = MessageBox.Show(
            $"Are you sure you want to remove/cancel listing #{listingId}?",
            "Confirm Removal",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes) return;

        var (success, message) = await _adminService.RemoveListingAsync(_authService.CurrentUser!.UserId, listingId);
        MessageBox.Show(message, success ? "Listing Removed" : "Error", MessageBoxButtons.OK, success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        await RefreshAllDataAsync();
    }
}
