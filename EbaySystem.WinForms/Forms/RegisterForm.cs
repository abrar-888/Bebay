using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class RegisterForm : Form
{
    private readonly AuthService _authService;
    public string RegisteredUsername { get; private set; } = string.Empty;

    private TextBox txtUsername = null!;
    private TextBox txtEmail = null!;
    private TextBox txtPassword = null!;
    private TextBox txtConfirmPassword = null!;
    private ComboBox cmbRole = null!;
    private NumericUpDown numInitialBalance = null!;
    private Button btnRegister = null!;
    private Button btnCancel = null!;
    private Label lblStatus = null!;
    private ErrorProvider errorProvider = null!;

    public RegisterForm(AuthService authService)
    {
        _authService = authService;
        InitializeCustomComponents();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "eBay Marketplace - Register New Account";
        this.Size = new Size(460, 480);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.BackColor = Color.FromArgb(248, 249, 250);

        errorProvider = new ErrorProvider();

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(25, 135, 84)
        };

        var lblTitle = new Label
        {
            Text = "Create an Account",
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlHeader.Controls.Add(lblTitle);

        int startY = 80;
        int spacing = 50;

        var lblUser = new Label { Text = "Username:", Location = new Point(40, startY), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        txtUsername = new TextBox { Location = new Point(170, startY - 3), Width = 230, Font = new Font("Segoe UI", 10f) };

        var lblEmail = new Label { Text = "Email Address:", Location = new Point(40, startY + spacing), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        txtEmail = new TextBox { Location = new Point(170, startY + spacing - 3), Width = 230, Font = new Font("Segoe UI", 10f) };

        var lblPass = new Label { Text = "Password:", Location = new Point(40, startY + spacing * 2), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        txtPassword = new TextBox { Location = new Point(170, startY + spacing * 2 - 3), Width = 230, Font = new Font("Segoe UI", 10f), UseSystemPasswordChar = true };

        var lblConfirm = new Label { Text = "Confirm Password:", Location = new Point(40, startY + spacing * 3), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        txtConfirmPassword = new TextBox { Location = new Point(170, startY + spacing * 3 - 3), Width = 230, Font = new Font("Segoe UI", 10f), UseSystemPasswordChar = true };

        var lblRole = new Label { Text = "Account Role:", Location = new Point(40, startY + spacing * 4), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        cmbRole = new ComboBox { Location = new Point(170, startY + spacing * 4 - 3), Width = 230, Font = new Font("Segoe UI", 10f), DropDownStyle = ComboBoxStyle.DropDownList };
        cmbRole.Items.AddRange(new object[] { "Buyer", "Seller" });
        cmbRole.SelectedIndex = 0;

        var lblBalance = new Label { Text = "Starting Balance ($):", Location = new Point(40, startY + spacing * 5), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        numInitialBalance = new NumericUpDown
        {
            Location = new Point(170, startY + spacing * 5 - 3),
            Width = 230,
            Font = new Font("Segoe UI", 10f),
            Minimum = 0,
            Maximum = 100000,
            Value = 1000,
            DecimalPlaces = 2
        };

        btnRegister = new Button
        {
            Text = "Register",
            Location = new Point(170, startY + spacing * 6 + 10),
            Width = 110,
            Height = 36,
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnRegister.FlatAppearance.BorderSize = 0;
        btnRegister.Click += async (s, e) => await HandleRegisterAsync();

        btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(290, startY + spacing * 6 + 10),
            Width = 110,
            Height = 36,
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.Click += (s, e) => this.Close();

        lblStatus = new Label
        {
            Location = new Point(40, startY + spacing * 7 + 10),
            Width = 360,
            Height = 30,
            ForeColor = Color.Crimson,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9f)
        };

        this.Controls.Add(pnlHeader);
        this.Controls.Add(lblUser);
        this.Controls.Add(txtUsername);
        this.Controls.Add(lblEmail);
        this.Controls.Add(txtEmail);
        this.Controls.Add(lblPass);
        this.Controls.Add(txtPassword);
        this.Controls.Add(lblConfirm);
        this.Controls.Add(txtConfirmPassword);
        this.Controls.Add(lblRole);
        this.Controls.Add(cmbRole);
        this.Controls.Add(lblBalance);
        this.Controls.Add(numInitialBalance);
        this.Controls.Add(btnRegister);
        this.Controls.Add(btnCancel);
        this.Controls.Add(lblStatus);
    }

    private async Task HandleRegisterAsync()
    {
        errorProvider.Clear();
        lblStatus.Text = "";

        if (string.IsNullOrWhiteSpace(txtUsername.Text) || txtUsername.Text.Trim().Length < 3)
        {
            errorProvider.SetError(txtUsername, "Username must be at least 3 characters.");
            return;
        }

        if (string.IsNullOrWhiteSpace(txtEmail.Text) || !txtEmail.Text.Contains('@') || !txtEmail.Text.Contains('.'))
        {
            errorProvider.SetError(txtEmail, "Please enter a valid email address.");
            return;
        }

        if (string.IsNullOrWhiteSpace(txtPassword.Text) || txtPassword.Text.Length < 4)
        {
            errorProvider.SetError(txtPassword, "Password must be at least 4 characters.");
            return;
        }

        if (txtPassword.Text != txtConfirmPassword.Text)
        {
            errorProvider.SetError(txtConfirmPassword, "Passwords do not match.");
            return;
        }

        var role = cmbRole.SelectedItem?.ToString() == "Seller" ? UserRole.Seller : UserRole.Buyer;
        btnRegister.Enabled = false;

        try
        {
            var (success, message, user) = await _authService.RegisterAsync(
                txtUsername.Text,
                txtEmail.Text,
                txtPassword.Text,
                role,
                numInitialBalance.Value);

            if (!success || user == null)
            {
                lblStatus.ForeColor = Color.Crimson;
                lblStatus.Text = message;
                btnRegister.Enabled = true;
                return;
            }

            RegisteredUsername = user.Username;
            MessageBox.Show("Registration successful! You may now sign in.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        catch (Exception ex)
        {
            lblStatus.ForeColor = Color.Crimson;
            lblStatus.Text = $"Error: {ex.Message}";
            btnRegister.Enabled = true;
        }
    }
}
