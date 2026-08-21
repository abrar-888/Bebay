using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class LoginForm : Form
{
    private readonly AuthService _authService;
    private readonly ListingService _listingService;
    private readonly TradingService _tradingService;
    private readonly AdminService _adminService;
    private readonly WalletService _walletService;

    private TextBox txtUsername = null!;
    private TextBox txtPassword = null!;
    private Button btnLogin = null!;
    private Button btnRegister = null!;
    private Label lblStatus = null!;
    private ErrorProvider errorProvider = null!;

    public LoginForm()
    {
        InitializeCustomComponents();
        _authService = new AuthService();
        _listingService = new ListingService();
        _tradingService = new TradingService();
        _adminService = new AdminService();
        _walletService = new WalletService();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "eBay Marketplace - Sign In";
        this.Size = new Size(420, 360);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.BackColor = Color.FromArgb(248, 249, 250);

        errorProvider = new ErrorProvider();

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            BackColor = Color.FromArgb(13, 110, 253)
        };

        var lblTitle = new Label
        {
            Text = "eBay Marketplace",
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlHeader.Controls.Add(lblTitle);

        var lblUser = new Label { Text = "Username:", Location = new Point(50, 95), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        txtUsername = new TextBox { Location = new Point(50, 120), Width = 300, Font = new Font("Segoe UI", 10.5f) };

        var lblPass = new Label { Text = "Password:", Location = new Point(50, 160), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        txtPassword = new TextBox { Location = new Point(50, 185), Width = 300, Font = new Font("Segoe UI", 10.5f), UseSystemPasswordChar = true };

        btnLogin = new Button
        {
            Text = "Log In",
            Location = new Point(50, 235),
            Width = 140,
            Height = 38,
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnLogin.FlatAppearance.BorderSize = 0;
        btnLogin.Click += async (s, e) => await HandleLoginAsync();

        btnRegister = new Button
        {
            Text = "Register Account",
            Location = new Point(210, 235),
            Width = 140,
            Height = 38,
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnRegister.FlatAppearance.BorderSize = 0;
        btnRegister.Click += (s, e) => OpenRegisterForm();

        lblStatus = new Label
        {
            Location = new Point(50, 285),
            Width = 300,
            Height = 30,
            ForeColor = Color.Crimson,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9f, FontStyle.Regular)
        };

        this.AcceptButton = btnLogin;

        this.Controls.Add(pnlHeader);
        this.Controls.Add(lblUser);
        this.Controls.Add(txtUsername);
        this.Controls.Add(lblPass);
        this.Controls.Add(txtPassword);
        this.Controls.Add(btnLogin);
        this.Controls.Add(btnRegister);
        this.Controls.Add(lblStatus);
    }

    private async Task HandleLoginAsync()
    {
        errorProvider.Clear();
        lblStatus.Text = "";

        if (string.IsNullOrWhiteSpace(txtUsername.Text))
        {
            errorProvider.SetError(txtUsername, "Please enter your username.");
            return;
        }

        if (string.IsNullOrWhiteSpace(txtPassword.Text))
        {
            errorProvider.SetError(txtPassword, "Please enter your password.");
            return;
        }

        btnLogin.Enabled = false;
        lblStatus.ForeColor = Color.FromArgb(13, 110, 253);
        lblStatus.Text = "Authenticating...";

        try
        {
            // Auto settle auctions on startup/login
            await _tradingService.SettleAuctionsAsync();

            var (success, message, user) = await _authService.LoginAsync(txtUsername.Text, txtPassword.Text);

            if (!success || user == null)
            {
                lblStatus.ForeColor = Color.Crimson;
                lblStatus.Text = message;
                btnLogin.Enabled = true;
                return;
            }

            lblStatus.Text = "";
            this.Hide();

            // Route to appropriate dashboard based on Role
            Form nextDashboard = user.Role switch
            {
                UserRole.Admin => new AdminDashboard(_authService, _adminService, _listingService, _tradingService),
                UserRole.Seller => new SellerDashboard(_authService, _listingService, _tradingService),
                UserRole.Buyer => new BuyerDashboard(_authService, _listingService, _tradingService, _walletService),
                _ => throw new InvalidOperationException("Unsupported user role")
            };

            nextDashboard.FormClosed += (s, e) =>
            {
                txtPassword.Text = "";
                this.Show();
                btnLogin.Enabled = true;
            };

            nextDashboard.Show();
        }
        catch (Exception ex)
        {
            lblStatus.ForeColor = Color.Crimson;
            lblStatus.Text = $"Error: {ex.Message}";
            btnLogin.Enabled = true;
        }
    }

    private void OpenRegisterForm()
    {
        var regForm = new RegisterForm(_authService);
        if (regForm.ShowDialog() == DialogResult.OK)
        {
            txtUsername.Text = regForm.RegisteredUsername;
            txtPassword.Focus();
        }
    }
}
