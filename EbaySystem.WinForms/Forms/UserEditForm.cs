using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class UserEditForm : Form
{
    private readonly User _user;
    private readonly AuthService _authService;
    private readonly AdminService _adminService;

    private ComboBox cmbRole = null!;
    private CheckBox chkIsActive = null!;
    private Button btnSave = null!;
    private Button btnDelete = null!;
    private Button btnCancel = null!;
    private Label lblStatus = null!;

    public UserEditForm(User user, AuthService authService, AdminService adminService)
    {
        _user = user;
        _authService = authService;
        _adminService = adminService;
        InitializeCustomComponents();
    }

    private void InitializeCustomComponents()
    {
        this.Text = $"Edit User: {_user.Username}";
        this.Size = new Size(420, 360);
        this.StartPosition = FormStartPosition.CenterParent;
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.BackColor = Color.FromArgb(248, 249, 250);

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 60,
            BackColor = Color.FromArgb(33, 37, 41)
        };

        var lblHeader = new Label
        {
            Text = $"Manage Account: {_user.Username}",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlHeader.Controls.Add(lblHeader);

        int startY = 80;
        int spacing = 35;

        var lblId = new Label { Text = $"User ID: #{_user.UserId}", Location = new Point(40, startY), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        var lblEmail = new Label { Text = $"Email: {_user.Email}", Location = new Point(40, startY + spacing), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };
        var lblBal = new Label { Text = $"Balance: ${_user.Balance:N2}", Location = new Point(40, startY + spacing * 2), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };

        var lblRole = new Label { Text = "Role:", Location = new Point(40, startY + spacing * 3), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        cmbRole = new ComboBox { Location = new Point(140, startY + spacing * 3 - 2), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };
        cmbRole.Items.AddRange(new object[] { "Buyer", "Seller", "Admin" });
        cmbRole.SelectedItem = _user.Role.ToString();

        chkIsActive = new CheckBox
        {
            Text = "Account is Active (Can log in and trade)",
            Location = new Point(40, startY + spacing * 4),
            AutoSize = true,
            Checked = _user.IsActive,
            Font = new Font("Segoe UI", 9.5f)
        };

        btnSave = new Button
        {
            Text = "Save Changes",
            Location = new Point(40, startY + spacing * 5 + 10),
            Width = 120,
            Height = 35,
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += async (s, e) => await HandleSaveAsync();

        btnDelete = new Button
        {
            Text = "Delete User",
            Location = new Point(170, startY + spacing * 5 + 10),
            Width = 110,
            Height = 35,
            BackColor = Color.FromArgb(220, 53, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnDelete.FlatAppearance.BorderSize = 0;
        btnDelete.Click += async (s, e) => await HandleDeleteAsync();

        btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(290, startY + spacing * 5 + 10),
            Width = 80,
            Height = 35,
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f),
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.Click += (s, e) => this.Close();

        lblStatus = new Label
        {
            Location = new Point(40, startY + spacing * 6 + 15),
            Width = 330,
            Height = 30,
            ForeColor = Color.Crimson,
            Font = new Font("Segoe UI", 9f)
        };

        this.Controls.Add(pnlHeader);
        this.Controls.Add(lblId);
        this.Controls.Add(lblEmail);
        this.Controls.Add(lblBal);
        this.Controls.Add(lblRole);
        this.Controls.Add(cmbRole);
        this.Controls.Add(chkIsActive);
        this.Controls.Add(btnSave);
        this.Controls.Add(btnDelete);
        this.Controls.Add(btnCancel);
        this.Controls.Add(lblStatus);
    }

    private async Task HandleSaveAsync()
    {
        if (_authService.CurrentUser == null) return;

        btnSave.Enabled = false;
        try
        {
            var selectedRole = Enum.Parse<UserRole>(cmbRole.SelectedItem!.ToString()!);
            if (selectedRole != _user.Role)
            {
                var (successRole, msgRole) = await _adminService.ChangeUserRoleAsync(_authService.CurrentUser.UserId, _user.UserId, selectedRole);
                if (!successRole)
                {
                    lblStatus.Text = msgRole;
                    btnSave.Enabled = true;
                    return;
                }
            }

            if (chkIsActive.Checked != _user.IsActive)
            {
                var (successActive, msgActive) = await _adminService.ToggleUserActiveStatusAsync(_authService.CurrentUser.UserId, _user.UserId, chkIsActive.Checked);
                if (!successActive)
                {
                    lblStatus.Text = msgActive;
                    btnSave.Enabled = true;
                    return;
                }
            }

            MessageBox.Show("User updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Error: {ex.Message}";
            btnSave.Enabled = true;
        }
    }

    private async Task HandleDeleteAsync()
    {
        if (_authService.CurrentUser == null) return;

        var confirm = MessageBox.Show(
            $"Are you sure you want to permanently delete user '{_user.Username}'?\n(Note: If the user has active orders, consider deactivating them instead).",
            "Confirm Delete",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (confirm != DialogResult.Yes) return;

        btnDelete.Enabled = false;
        try
        {
            var (success, message) = await _adminService.DeleteUserAsync(_authService.CurrentUser.UserId, _user.UserId);
            if (!success)
            {
                MessageBox.Show(message, "Notice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                btnDelete.Enabled = true;
                return;
            }

            MessageBox.Show("User deleted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Delete failed: {ex.Message}";
            btnDelete.Enabled = true;
        }
    }
}
