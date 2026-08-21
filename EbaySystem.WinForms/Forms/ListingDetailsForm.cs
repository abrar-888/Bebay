using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class ListingDetailsForm : Form
{
    private readonly int _listingId;
    private readonly ListingService _listingService;

    private Label lblTitle = null!;
    private Label lblTypeStatus = null!;
    private Label lblPrice = null!;
    private Label lblSeller = null!;
    private Label lblEndsAt = null!;
    private TextBox txtDescription = null!;
    private DataGridView dgvBids = null!;

    public ListingDetailsForm(int listingId, ListingService listingService)
    {
        _listingId = listingId;
        _listingService = listingService;
        InitializeCustomComponents();
        this.Load += async (s, e) => await LoadDetailsAsync();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "Listing Details & Bid History";
        this.Size = new Size(600, 520);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.BackColor = Color.FromArgb(248, 249, 250);

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 65,
            BackColor = Color.FromArgb(33, 37, 41)
        };

        lblTitle = new Label
        {
            Text = "Loading Listing Details...",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlHeader.Controls.Add(lblTitle);

        var grpInfo = new GroupBox
        {
            Text = "Item Information",
            Location = new Point(20, 80),
            Size = new Size(545, 180),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        lblTypeStatus = new Label { Location = new Point(20, 30), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular) };
        lblPrice = new Label { Location = new Point(20, 55), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular) };
        lblSeller = new Label { Location = new Point(280, 30), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular) };
        lblEndsAt = new Label { Location = new Point(280, 55), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular) };

        var lblDescHeader = new Label { Text = "Description:", Location = new Point(20, 80), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        txtDescription = new TextBox
        {
            Location = new Point(20, 102),
            Size = new Size(505, 65),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular),
            BackColor = Color.White
        };

        grpInfo.Controls.Add(lblTypeStatus);
        grpInfo.Controls.Add(lblPrice);
        grpInfo.Controls.Add(lblSeller);
        grpInfo.Controls.Add(lblEndsAt);
        grpInfo.Controls.Add(lblDescHeader);
        grpInfo.Controls.Add(txtDescription);

        var grpBids = new GroupBox
        {
            Text = "Bid History",
            Location = new Point(20, 270),
            Size = new Size(545, 185),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        dgvBids = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular)
        };
        grpBids.Controls.Add(dgvBids);

        var btnClose = new Button
        {
            Text = "Close",
            Location = new Point(465, 460),
            Size = new Size(100, 30),
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f)
        };
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Click += (s, e) => this.Close();

        this.Controls.Add(pnlHeader);
        this.Controls.Add(grpInfo);
        this.Controls.Add(grpBids);
        this.Controls.Add(btnClose);
    }

    private async Task LoadDetailsAsync()
    {
        try
        {
            var (listing, bids) = await _listingService.GetListingDetailsAsync(_listingId);
            if (listing == null)
            {
                lblTitle.Text = "Listing Not Found";
                return;
            }

            lblTitle.Text = listing.Title;
            lblTypeStatus.Text = $"Type: {listing.Type} | Status: {listing.Status}";
            lblPrice.Text = listing.Type == ListingType.Auction
                ? $"Current Bid / Start: ${listing.EffectiveCurrentPrice:N2}"
                : $"Unit Price: ${listing.Price:N2} (Stock: {listing.Quantity})";

            lblSeller.Text = $"Seller: {listing.SellerUsername}";
            lblEndsAt.Text = listing.EndsAt.HasValue
                ? $"Ends: {listing.EndsAt.Value:yyyy-MM-dd HH:mm UTC}"
                : "No Expiration (Direct Sale)";

            txtDescription.Text = listing.Description;

            if (listing.Type == ListingType.Auction)
            {
                dgvBids.DataSource = bids.Select(b => new
                {
                    BidId = b.BidId,
                    Bidder = b.BidderUsername,
                    Amount = $"${b.Amount:N2}",
                    PlacedAt = b.PlacedAt.ToString("yyyy-MM-dd HH:mm")
                }).ToList();
            }
            else
            {
                dgvBids.Visible = false;
                var lblDirect = new Label
                {
                    Text = "Direct Sale listing does not have bid history.",
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Italic),
                    ForeColor = Color.Gray
                };
                dgvBids.Parent.Controls.Add(lblDirect);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load details: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
