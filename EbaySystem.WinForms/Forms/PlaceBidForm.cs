using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class PlaceBidForm : Form
{
    private readonly Listing _listing;
    private readonly AuthService _authService;
    private readonly TradingService _tradingService;

    private NumericUpDown numBidAmount = null!;
    private Label lblCurrentHigh = null!;
    private Label lblMinBid = null!;
    private Label lblBuyerBalance = null!;
    private Button btnSubmitBid = null!;
    private Button btnCancel = null!;
    private Label lblStatus = null!;
    private ErrorProvider errorProvider = null!;

    public PlaceBidForm(Listing listing, AuthService authService, TradingService tradingService)
    {
        _listing = listing;
        _authService = authService;
        _tradingService = tradingService;
        InitializeCustomComponents();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "Place a Bid - Auction";
        this.Size = new Size(460, 400);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.BackColor = Color.FromArgb(248, 249, 250);

        errorProvider = new ErrorProvider();

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(253, 126, 20) // Orange auction theme
        };

        var lblHeader = new Label
        {
            Text = $"Bid on: {_listing.Title}",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlHeader.Controls.Add(lblHeader);

        int startY = 80;
        int spacing = 35;

        decimal currentHighest = _listing.CurrentHighestBid ?? _listing.Price;
        decimal minRequiredBid = _listing.CurrentHighestBid.HasValue ? _listing.CurrentHighestBid.Value + 1.00m : _listing.Price;

        var lblStartPrice = new Label
        {
            Text = $"Starting Price: ${_listing.Price:N2}",
            Location = new Point(40, startY),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f)
        };

        lblCurrentHigh = new Label
        {
            Text = _listing.CurrentHighestBid.HasValue
                ? $"Current Highest Bid: ${_listing.CurrentHighestBid.Value:N2} (by {_listing.LeadingBidderUsername ?? "Anonymous"})"
                : "Current Highest Bid: No bids placed yet",
            Location = new Point(40, startY + spacing),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(214, 51, 132)
        };

        lblMinBid = new Label
        {
            Text = $"Minimum Bid Required: ${minRequiredBid:N2}",
            Location = new Point(40, startY + spacing * 2),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Italic)
        };

        var lblYourBid = new Label
        {
            Text = "Your Bid Amount ($):",
            Location = new Point(40, startY + spacing * 3),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold)
        };

        numBidAmount = new NumericUpDown
        {
            Location = new Point(200, startY + spacing * 3 - 2),
            Width = 140,
            Font = new Font("Segoe UI", 10f),
            Minimum = 1,
            Maximum = 1000000,
            Value = minRequiredBid,
            DecimalPlaces = 2
        };

        decimal currentBalance = _authService.CurrentUser?.Balance ?? 0m;
        lblBuyerBalance = new Label
        {
            Text = $"Your Wallet Balance: ${currentBalance:N2}",
            Location = new Point(40, startY + spacing * 4),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Italic),
            ForeColor = currentBalance >= minRequiredBid ? Color.FromArgb(25, 135, 84) : Color.Crimson
        };

        btnSubmitBid = new Button
        {
            Text = "Submit Bid",
            Location = new Point(40, startY + spacing * 5 + 10),
            Width = 140,
            Height = 38,
            BackColor = Color.FromArgb(253, 126, 20),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSubmitBid.FlatAppearance.BorderSize = 0;
        btnSubmitBid.Click += async (s, e) => await HandlePlaceBidAsync();

        btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(190, startY + spacing * 5 + 10),
            Width = 110,
            Height = 38,
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f),
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.Click += (s, e) => this.Close();

        lblStatus = new Label
        {
            Location = new Point(40, startY + spacing * 6 + 15),
            Width = 380,
            Height = 30,
            ForeColor = Color.Crimson,
            Font = new Font("Segoe UI", 9f)
        };

        this.Controls.Add(pnlHeader);
        this.Controls.Add(lblStartPrice);
        this.Controls.Add(lblCurrentHigh);
        this.Controls.Add(lblMinBid);
        this.Controls.Add(lblYourBid);
        this.Controls.Add(numBidAmount);
        this.Controls.Add(lblBuyerBalance);
        this.Controls.Add(btnSubmitBid);
        this.Controls.Add(btnCancel);
        this.Controls.Add(lblStatus);
    }

    private async Task HandlePlaceBidAsync()
    {
        errorProvider.Clear();
        lblStatus.Text = "";

        if (_authService.CurrentUser == null)
        {
            lblStatus.Text = "You must be logged in to place a bid.";
            return;
        }

        decimal amount = numBidAmount.Value;
        if (_authService.CurrentUser.Balance < amount)
        {
            errorProvider.SetError(numBidAmount, "Bid amount exceeds your current wallet balance.");
            lblStatus.Text = "Please top up your wallet balance first.";
            return;
        }

        btnSubmitBid.Enabled = false;

        try
        {
            var (success, message, bid) = await _tradingService.PlaceBidAsync(
                _authService.CurrentUser.UserId,
                _listing.ListingId,
                amount);

            if (!success || bid == null)
            {
                lblStatus.Text = message;
                btnSubmitBid.Enabled = true;
                return;
            }

            MessageBox.Show(
                $"Bid of ${amount:N2} was successfully recorded!\n\nYou are currently the highest bidder.",
                "Bid Confirmed",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Failed to place bid: {ex.Message}";
            btnSubmitBid.Enabled = true;
        }
    }
}
