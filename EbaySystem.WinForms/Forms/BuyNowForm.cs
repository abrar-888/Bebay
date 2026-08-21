using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class BuyNowForm : Form
{
    private readonly Listing _listing;
    private readonly AuthService _authService;
    private readonly TradingService _tradingService;

    private NumericUpDown numQuantity = null!;
    private Label lblUnitPrice = null!;
    private Label lblTotalPrice = null!;
    private Label lblBuyerBalance = null!;
    private Button btnConfirmBuy = null!;
    private Button btnCancel = null!;
    private Label lblStatus = null!;
    private ErrorProvider errorProvider = null!;

    public BuyNowForm(Listing listing, AuthService authService, TradingService tradingService)
    {
        _listing = listing;
        _authService = authService;
        _tradingService = tradingService;
        InitializeCustomComponents();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "Purchase Item - Buy Now";
        this.Size = new Size(460, 380);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.BackColor = Color.FromArgb(248, 249, 250);

        errorProvider = new ErrorProvider();

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(13, 110, 253)
        };

        var lblHeader = new Label
        {
            Text = $"Buy Now: {_listing.Title}",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlHeader.Controls.Add(lblHeader);

        int startY = 80;
        int spacing = 35;

        lblUnitPrice = new Label
        {
            Text = $"Unit Price: ${_listing.Price:N2}",
            Location = new Point(40, startY),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f)
        };

        var lblStock = new Label
        {
            Text = $"Available Stock: {_listing.Quantity} units",
            Location = new Point(40, startY + spacing),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f)
        };

        var lblQty = new Label
        {
            Text = "Quantity to Buy:",
            Location = new Point(40, startY + spacing * 2),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold)
        };

        numQuantity = new NumericUpDown
        {
            Location = new Point(200, startY + spacing * 2 - 2),
            Width = 100,
            Font = new Font("Segoe UI", 10f),
            Minimum = 1,
            Maximum = Math.Max(1, _listing.Quantity),
            Value = 1
        };
        numQuantity.ValueChanged += (s, e) => UpdateCalculatedTotal();

        lblTotalPrice = new Label
        {
            Text = $"Total Amount: ${_listing.Price:N2}",
            Location = new Point(40, startY + spacing * 3),
            AutoSize = true,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = Color.FromArgb(13, 110, 253)
        };

        decimal currentBalance = _authService.CurrentUser?.Balance ?? 0m;
        lblBuyerBalance = new Label
        {
            Text = $"Your Wallet Balance: ${currentBalance:N2}",
            Location = new Point(40, startY + spacing * 4),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Italic),
            ForeColor = currentBalance >= _listing.Price ? Color.FromArgb(25, 135, 84) : Color.Crimson
        };

        btnConfirmBuy = new Button
        {
            Text = "Confirm Purchase",
            Location = new Point(40, startY + spacing * 5 + 10),
            Width = 170,
            Height = 38,
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnConfirmBuy.FlatAppearance.BorderSize = 0;
        btnConfirmBuy.Click += async (s, e) => await ExecutePurchaseAsync();

        btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(230, startY + spacing * 5 + 10),
            Width = 120,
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
        this.Controls.Add(lblUnitPrice);
        this.Controls.Add(lblStock);
        this.Controls.Add(lblQty);
        this.Controls.Add(numQuantity);
        this.Controls.Add(lblTotalPrice);
        this.Controls.Add(lblBuyerBalance);
        this.Controls.Add(btnConfirmBuy);
        this.Controls.Add(btnCancel);
        this.Controls.Add(lblStatus);
    }

    private void UpdateCalculatedTotal()
    {
        decimal total = _listing.Price * numQuantity.Value;
        lblTotalPrice.Text = $"Total Amount: ${total:N2}";

        decimal currentBalance = _authService.CurrentUser?.Balance ?? 0m;
        if (currentBalance < total)
        {
            lblBuyerBalance.ForeColor = Color.Crimson;
            lblBuyerBalance.Text = $"Your Wallet Balance: ${currentBalance:N2} (Insufficient Funds!)";
        }
        else
        {
            lblBuyerBalance.ForeColor = Color.FromArgb(25, 135, 84);
            lblBuyerBalance.Text = $"Your Wallet Balance: ${currentBalance:N2}";
        }
    }

    private async Task ExecutePurchaseAsync()
    {
        errorProvider.Clear();
        lblStatus.Text = "";

        if (_authService.CurrentUser == null)
        {
            lblStatus.Text = "You must be logged in to purchase.";
            return;
        }

        int qty = (int)numQuantity.Value;
        decimal total = _listing.Price * qty;

        if (_authService.CurrentUser.Balance < total)
        {
            errorProvider.SetError(btnConfirmBuy, "Insufficient wallet balance.");
            lblStatus.Text = "Please top up your wallet balance first.";
            return;
        }

        btnConfirmBuy.Enabled = false;

        try
        {
            var (success, message, order) = await _tradingService.BuyNowAsync(
                _authService.CurrentUser.UserId,
                _listing.ListingId,
                qty);

            if (!success || order == null)
            {
                lblStatus.Text = message;
                btnConfirmBuy.Enabled = true;
                return;
            }

            await _authService.RefreshCurrentUserAsync();

            MessageBox.Show(
                $"Purchase Completed!\n\nOrder ID: #{order.OrderId}\nItem: {_listing.Title}\nQuantity: {qty}\nTotal Paid: ${order.TotalPrice:N2}\n\nRemaining Balance: ${_authService.CurrentUser.Balance:N2}",
                "Purchase Receipt",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Purchase failed: {ex.Message}";
            btnConfirmBuy.Enabled = true;
        }
    }
}
