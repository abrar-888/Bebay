using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class AddFundsForm : Form
{
    private readonly AuthService _authService;
    private readonly WalletService _walletService;

    private Label lblCurrentBalance = null!;
    private NumericUpDown numAmount = null!;
    private Button btnDeposit = null!;
    private Button btnCancel = null!;
    private Label lblStatus = null!;

    public AddFundsForm(AuthService authService, WalletService walletService)
    {
        _authService = authService;
        _walletService = walletService;
        InitializeCustomComponents();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "Top Up Wallet Balance";
        this.Size = new Size(420, 360);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.BackColor = Color.FromArgb(248, 249, 250);

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(25, 135, 84)
        };

        var lblHeader = new Label
        {
            Text = "Deposit Funds into Wallet",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlHeader.Controls.Add(lblHeader);

        decimal curBal = _authService.CurrentUser?.Balance ?? 0m;
        lblCurrentBalance = new Label
        {
            Text = $"Current Balance: ${curBal:N2}",
            Location = new Point(40, 80),
            AutoSize = true,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 135, 84)
        };

        var lblDeposit = new Label
        {
            Text = "Deposit Amount ($):",
            Location = new Point(40, 120),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f)
        };

        numAmount = new NumericUpDown
        {
            Location = new Point(190, 118),
            Width = 170,
            Font = new Font("Segoe UI", 10f),
            Minimum = 1,
            Maximum = 50000,
            Value = 100,
            DecimalPlaces = 2
        };

        // Quick add buttons
        var pnlQuick = new FlowLayoutPanel
        {
            Location = new Point(40, 160),
            Size = new Size(330, 40)
        };

        int[] presets = { 50, 100, 250, 500, 1000 };
        foreach (int p in presets)
        {
            var btn = new Button
            {
                Text = $"+${p}",
                Width = 58,
                Height = 30,
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand
            };
            btn.Click += (s, e) => numAmount.Value = Math.Min(50000, numAmount.Value + p);
            pnlQuick.Controls.Add(btn);
        }

        btnDeposit = new Button
        {
            Text = "Confirm Deposit",
            Location = new Point(40, 220),
            Width = 160,
            Height = 38,
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnDeposit.FlatAppearance.BorderSize = 0;
        btnDeposit.Click += async (s, e) => await HandleDepositAsync();

        btnCancel = new Button
        {
            Text = "Close",
            Location = new Point(210, 220),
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
            Location = new Point(40, 270),
            Width = 330,
            Height = 35,
            ForeColor = Color.DarkSlateGray,
            Font = new Font("Segoe UI", 9f)
        };

        this.Controls.Add(pnlHeader);
        this.Controls.Add(lblCurrentBalance);
        this.Controls.Add(lblDeposit);
        this.Controls.Add(numAmount);
        this.Controls.Add(pnlQuick);
        this.Controls.Add(btnDeposit);
        this.Controls.Add(btnCancel);
        this.Controls.Add(lblStatus);
    }

    private async Task HandleDepositAsync()
    {
        lblStatus.Text = "";
        if (_authService.CurrentUser == null)
            return;

        btnDeposit.Enabled = false;
        try
        {
            var (success, message, newBalance) = await _walletService.AddFundsAsync(
                _authService.CurrentUser.UserId,
                numAmount.Value);

            if (!success)
            {
                lblStatus.ForeColor = Color.Crimson;
                lblStatus.Text = message;
                btnDeposit.Enabled = true;
                return;
            }

            await _authService.RefreshCurrentUserAsync();
            lblCurrentBalance.Text = $"Current Balance: ${_authService.CurrentUser.Balance:N2}";
            lblStatus.ForeColor = Color.FromArgb(25, 135, 84);
            lblStatus.Text = message;

            MessageBox.Show(
                $"Funds added successfully!\n\nNew Wallet Balance: ${_authService.CurrentUser.Balance:N2}",
                "Deposit Successful",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        catch (Exception ex)
        {
            lblStatus.ForeColor = Color.Crimson;
            lblStatus.Text = $"Deposit failed: {ex.Message}";
            btnDeposit.Enabled = true;
        }
    }
}
