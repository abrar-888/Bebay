using EbaySystem.Core.Models;
using EbaySystem.Core.Services;

namespace EbaySystem.WinForms.Forms;

public partial class ListingForm : Form
{
    private readonly AuthService _authService;
    private readonly ListingService _listingService;

    private TextBox txtTitle = null!;
    private TextBox txtDescription = null!;
    private ComboBox cmbCategory = null!;
    private RadioButton radDirectSale = null!;
    private RadioButton radAuction = null!;
    private Label lblPrice = null!;
    private NumericUpDown numPrice = null!;
    private Label lblQuantity = null!;
    private NumericUpDown numQuantity = null!;
    private Label lblDuration = null!;
    private NumericUpDown numDurationDays = null!;
    private Button btnSave = null!;
    private Button btnCancel = null!;
    private Label lblStatus = null!;
    private ErrorProvider errorProvider = null!;

    public ListingForm(AuthService authService, ListingService listingService)
    {
        _authService = authService;
        _listingService = listingService;
        InitializeCustomComponents();
    }

    private void InitializeCustomComponents()
    {
        this.Text = "eBay Marketplace - Post New Listing";
        this.Size = new Size(520, 520);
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
            Text = "Create New Marketplace Listing",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlHeader.Controls.Add(lblHeader);

        int startY = 75;
        int spacing = 45;

        var lblT = new Label { Text = "Title:", Location = new Point(35, startY), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        txtTitle = new TextBox { Location = new Point(170, startY - 2), Width = 300, Font = new Font("Segoe UI", 9.5f) };

        var lblCat = new Label { Text = "Category:", Location = new Point(35, startY + spacing), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        cmbCategory = new ComboBox { Location = new Point(170, startY + spacing - 2), Width = 300, Font = new Font("Segoe UI", 9.5f), DropDownStyle = ComboBoxStyle.DropDownList };
        cmbCategory.Items.AddRange(new object[] { "Electronics", "Watches", "Books", "Gaming", "Home", "Fashion", "Collectibles", "Vehicles" });
        cmbCategory.SelectedIndex = 0;

        var lblType = new Label { Text = "Listing Type:", Location = new Point(35, startY + spacing * 2), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        radDirectSale = new RadioButton { Text = "Direct Sale (Fixed Price)", Location = new Point(170, startY + spacing * 2 - 2), AutoSize = true, Checked = true, Font = new Font("Segoe UI", 9.5f) };
        radAuction = new RadioButton { Text = "Auction (Bidding)", Location = new Point(330, startY + spacing * 2 - 2), AutoSize = true, Font = new Font("Segoe UI", 9.5f) };

        radDirectSale.CheckedChanged += (s, e) => ToggleTypeControls();
        radAuction.CheckedChanged += (s, e) => ToggleTypeControls();

        lblPrice = new Label { Text = "Price ($):", Location = new Point(35, startY + spacing * 3), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        numPrice = new NumericUpDown
        {
            Location = new Point(170, startY + spacing * 3 - 2),
            Width = 150,
            Font = new Font("Segoe UI", 9.5f),
            Minimum = 1,
            Maximum = 1000000,
            Value = 50,
            DecimalPlaces = 2
        };

        lblQuantity = new Label { Text = "Quantity:", Location = new Point(35, startY + spacing * 4), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        numQuantity = new NumericUpDown
        {
            Location = new Point(170, startY + spacing * 4 - 2),
            Width = 150,
            Font = new Font("Segoe UI", 9.5f),
            Minimum = 1,
            Maximum = 10000,
            Value = 1
        };

        lblDuration = new Label { Text = "Duration (Days):", Location = new Point(35, startY + spacing * 4), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), Visible = false };
        numDurationDays = new NumericUpDown
        {
            Location = new Point(170, startY + spacing * 4 - 2),
            Width = 150,
            Font = new Font("Segoe UI", 9.5f),
            Minimum = 1,
            Maximum = 30,
            Value = 5,
            Visible = false
        };

        var lblDesc = new Label { Text = "Description:", Location = new Point(35, startY + spacing * 5), AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
        txtDescription = new TextBox
        {
            Location = new Point(170, startY + spacing * 5 - 2),
            Width = 300,
            Height = 70,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 9.5f)
        };

        btnSave = new Button
        {
            Text = "Publish Listing",
            Location = new Point(170, startY + spacing * 7 - 5),
            Width = 140,
            Height = 38,
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += async (s, e) => await HandleSaveListingAsync();

        btnCancel = new Button
        {
            Text = "Cancel",
            Location = new Point(320, startY + spacing * 7 - 5),
            Width = 110,
            Height = 38,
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
            Location = new Point(35, startY + spacing * 8),
            Width = 435,
            Height = 30,
            ForeColor = Color.Crimson,
            Font = new Font("Segoe UI", 9f)
        };

        this.Controls.Add(pnlHeader);
        this.Controls.Add(lblT);
        this.Controls.Add(txtTitle);
        this.Controls.Add(lblCat);
        this.Controls.Add(cmbCategory);
        this.Controls.Add(lblType);
        this.Controls.Add(radDirectSale);
        this.Controls.Add(radAuction);
        this.Controls.Add(lblPrice);
        this.Controls.Add(numPrice);
        this.Controls.Add(lblQuantity);
        this.Controls.Add(numQuantity);
        this.Controls.Add(lblDuration);
        this.Controls.Add(numDurationDays);
        this.Controls.Add(lblDesc);
        this.Controls.Add(txtDescription);
        this.Controls.Add(btnSave);
        this.Controls.Add(btnCancel);
        this.Controls.Add(lblStatus);
    }

    private void ToggleTypeControls()
    {
        if (radAuction.Checked)
        {
            lblPrice.Text = "Starting Bid ($):";
            lblQuantity.Visible = false;
            numQuantity.Visible = false;
            lblDuration.Visible = true;
            numDurationDays.Visible = true;
        }
        else
        {
            lblPrice.Text = "Price ($):";
            lblQuantity.Visible = true;
            numQuantity.Visible = true;
            lblDuration.Visible = false;
            numDurationDays.Visible = false;
        }
    }

    private async Task HandleSaveListingAsync()
    {
        errorProvider.Clear();
        lblStatus.Text = "";

        if (string.IsNullOrWhiteSpace(txtTitle.Text) || txtTitle.Text.Trim().Length < 3)
        {
            errorProvider.SetError(txtTitle, "Title must be at least 3 characters.");
            return;
        }

        if (cmbCategory.SelectedItem == null)
        {
            errorProvider.SetError(cmbCategory, "Please select a category.");
            return;
        }

        if (_authService.CurrentUser == null)
        {
            lblStatus.Text = "You must be logged in to create listings.";
            return;
        }

        btnSave.Enabled = false;

        try
        {
            if (radDirectSale.Checked)
            {
                var (success, message, listing) = await _listingService.CreateDirectSaleAsync(
                    _authService.CurrentUser.UserId,
                    txtTitle.Text,
                    txtDescription.Text,
                    cmbCategory.SelectedItem.ToString()!,
                    numPrice.Value,
                    (int)numQuantity.Value);

                if (!success)
                {
                    lblStatus.Text = message;
                    btnSave.Enabled = true;
                    return;
                }
            }
            else
            {
                var (success, message, listing) = await _listingService.CreateAuctionAsync(
                    _authService.CurrentUser.UserId,
                    txtTitle.Text,
                    txtDescription.Text,
                    cmbCategory.SelectedItem.ToString()!,
                    numPrice.Value,
                    TimeSpan.FromDays((double)numDurationDays.Value));

                if (!success)
                {
                    lblStatus.Text = message;
                    btnSave.Enabled = true;
                    return;
                }
            }

            MessageBox.Show("Listing published successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Error: {ex.Message}";
            btnSave.Enabled = true;
        }
    }
}
