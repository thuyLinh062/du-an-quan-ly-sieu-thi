using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SupermarketManagementSystem.Services;

namespace SupermarketManagementSystem.Forms
{
    public class UcCustomer : UserControl
    {
        private readonly ISessionContext _session;
        private readonly CustomerService _customerService;

        private List<Customer> _allCustomers = new();
        private Customer? _selectedCustomer;
        private bool _isRendering;

        // Cột trái: tìm kiếm & danh sách
        private readonly TextBox _txtSearch = new()
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Lọc nhanh theo mã KH, họ tên, SĐT, địa chỉ..."
        };
        private readonly TextBox _txtFindPhone = new()
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Nhập chính xác SĐT để tra cứu (UC02)..."
        };
        private readonly Button _btnFindPhone = new() { Text = "Tìm SĐT", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly Button _btnRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvCustomers = CreateReadOnlyGrid();
        private readonly Label _lblCount = new() { AutoSize = true, ForeColor = Color.FromArgb(30, 64, 175), Text = "Tổng: 0 khách hàng" };

        // Cột phải: thông tin hồ sơ
        private readonly TextBox _txtCustomerId = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtFullName = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtPhone = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtAddress = new() { Dock = DockStyle.Fill };

        private readonly Label _lblPoints = new() { AutoSize = true, Text = "0" };
        private readonly Label _lblTotalSpent = new() { AutoSize = true, Text = "0 đ" };
        private readonly Label _lblTier = new() { AutoSize = true, Text = "Standard", ForeColor = Color.FromArgb(30, 64, 175) };

        private readonly Button _btnNew = new() { Text = "Làm mới / Thêm mới", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        private readonly Button _btnCreate = new()
        {
            Text = "Thêm khách hàng",
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            BackColor = Color.FromArgb(22, 163, 74),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        private readonly Button _btnUpdate = new()
        {
            Text = "Cập nhật thông tin",
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Enabled = false
        };

        // Khung điều chỉnh điểm (chỉ Quản lý - BR12)
        private readonly NumericUpDown _numPointDelta = new()
        {
            Minimum = -1000000,
            Maximum = 1000000,
            Value = 0,
            ThousandsSeparator = true,
            Dock = DockStyle.Fill
        };
        private readonly Button _btnAdjustPoints = new()
        {
            Text = "Điều chỉnh điểm",
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            BackColor = Color.FromArgb(217, 119, 6),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Enabled = false
        };
        private readonly Label _lblAdjustHint = new() { AutoSize = true, ForeColor = Color.DimGray };

        public UcCustomer(ISessionContext session, CustomerService customerService)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _customerService = customerService ?? throw new ArgumentNullException(nameof(customerService));

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.WhiteSmoke;
            Padding = new Padding(12);

            BuildLayout();
            ConfigureGrid();
            BindEvents();
            ApplyRolePermissions();

            ResumeLayout(false);
            PerformLayout();

            Load += (_, _) =>
            {
                LoadCustomers();
                EnterAddMode();
            };
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            root.Controls.Add(BuildLeftPanel(), 0, 0);
            root.Controls.Add(BuildRightPanel(), 1, 0);
            Controls.Add(root);
        }

        private Control BuildLeftPanel()
        {
            var group = new GroupBox
            {
                Text = "Danh sách khách hàng thành viên",
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Hàng lọc nhanh
            var filterBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            };
            filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            filterBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            filterBar.Controls.Add(_txtSearch, 0, 0);
            filterBar.Controls.Add(_btnRefresh, 1, 0);

            // Hàng tìm chính xác theo SĐT (gọi CustomerService.FindByPhone)
            var phoneBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8)
            };
            phoneBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            phoneBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            phoneBar.Controls.Add(_txtFindPhone, 0, 0);
            phoneBar.Controls.Add(_btnFindPhone, 1, 0);

            _lblCount.Font = new Font(Font, FontStyle.Bold);
            _lblCount.Margin = new Padding(0, 6, 0, 0);

            layout.Controls.Add(filterBar, 0, 0);
            layout.Controls.Add(phoneBar, 0, 1);
            layout.Controls.Add(_dgvCustomers, 0, 2);
            layout.Controls.Add(_lblCount, 0, 3);

            group.Controls.Add(layout);
            return group;
        }

        private Control BuildRightPanel()
        {
            var scrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(8, 0, 0, 0)
            };

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 1,
                RowCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Nhóm 1: Hồ sơ khách hàng
            var profileGroup = new GroupBox
            {
                Text = "Thông tin khách hàng",
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 0, 10)
            };

            var form = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 9,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < 9; i++)
                form.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var boldFont = new Font(Font, FontStyle.Bold);
            _lblPoints.Font = boldFont;
            _lblTotalSpent.Font = boldFont;
            _lblTier.Font = boldFont;

            form.Controls.Add(MakeLabel("Mã KH:"), 0, 0);
            form.Controls.Add(_txtCustomerId, 1, 0);

            form.Controls.Add(MakeLabel("Họ và tên:"), 0, 1);
            form.Controls.Add(_txtFullName, 1, 1);

            form.Controls.Add(MakeLabel("Số điện thoại:"), 0, 2);
            form.Controls.Add(_txtPhone, 1, 2);

            form.Controls.Add(MakeLabel("Địa chỉ:"), 0, 3);
            form.Controls.Add(_txtAddress, 1, 3);

            form.Controls.Add(MakeLabel("Điểm tích lũy:"), 0, 4);
            form.Controls.Add(_lblPoints, 1, 4);

            form.Controls.Add(MakeLabel("Tổng chi tiêu:"), 0, 5);
            form.Controls.Add(_lblTotalSpent, 1, 5);

            form.Controls.Add(MakeLabel("Hạng thành viên:"), 0, 6);
            form.Controls.Add(_lblTier, 1, 6);

            var ruleNote = new Label
            {
                Text = $"Tích điểm: {Customer.PointEarnUnit:N0} đ = 1 điểm (BR02) | Quy đổi: 1 điểm = {Customer.PointValue:N0} đ (BR03)\n" +
                       $"Mốc hạng: Silver ≥ {Customer.SilverThreshold:N0} đ | Gold ≥ {Customer.GoldThreshold:N0} đ | VIP ≥ {Customer.VipThreshold:N0} đ",
                AutoSize = true,
                ForeColor = Color.DimGray,
                Margin = new Padding(0, 6, 0, 8)
            };
            form.SetColumnSpan(ruleNote, 2);
            form.Controls.Add(ruleNote, 0, 7);

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = true,
                Margin = new Padding(0, 4, 0, 0)
            };
            actions.Controls.Add(_btnNew);
            actions.Controls.Add(_btnCreate);
            actions.Controls.Add(_btnUpdate);
            form.SetColumnSpan(actions, 2);
            form.Controls.Add(actions, 0, 8);

            profileGroup.Controls.Add(form);

            // Nhóm 2: Điều chỉnh điểm thủ công (chỉ Quản lý - BR12)
            var adjustGroup = new GroupBox
            {
                Text = "Điều chỉnh điểm thủ công (chỉ Quản lý — BR12)",
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10)
            };

            var adjustLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 3,
                RowCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            adjustLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            adjustLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            adjustLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            adjustLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            adjustLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            adjustLayout.Controls.Add(MakeLabel("Số điểm (+/-):"), 0, 0);
            adjustLayout.Controls.Add(_numPointDelta, 1, 0);
            adjustLayout.Controls.Add(_btnAdjustPoints, 2, 0);

            _lblAdjustHint.Margin = new Padding(0, 6, 0, 0);
            adjustLayout.SetColumnSpan(_lblAdjustHint, 3);
            adjustLayout.Controls.Add(_lblAdjustHint, 0, 1);

            adjustGroup.Controls.Add(adjustLayout);

            stack.Controls.Add(profileGroup, 0, 0);
            stack.Controls.Add(adjustGroup, 0, 1);
            scrollHost.Controls.Add(stack);
            return scrollHost;
        }

        private static Label MakeLabel(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 8, 6)
        };

        private static DataGridView CreateReadOnlyGrid() => new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            BackgroundColor = Color.White
        };

        private void ConfigureGrid()
        {
            _dgvCustomers.Columns.Add("CustomerId", "Mã KH");
            _dgvCustomers.Columns.Add("FullName", "Họ và tên");
            _dgvCustomers.Columns.Add("PhoneNumber", "SĐT");
            _dgvCustomers.Columns.Add("Address", "Địa chỉ");
            _dgvCustomers.Columns.Add("ShoppingPoints", "Điểm");
            _dgvCustomers.Columns.Add("TotalSpent", "Tổng chi tiêu");
            _dgvCustomers.Columns.Add("Tier", "Hạng");

            _dgvCustomers.Columns["CustomerId"]!.FillWeight = 60;
            _dgvCustomers.Columns["FullName"]!.FillWeight = 145;
            _dgvCustomers.Columns["PhoneNumber"]!.FillWeight = 95;
            _dgvCustomers.Columns["Address"]!.FillWeight = 120;
            _dgvCustomers.Columns["ShoppingPoints"]!.FillWeight = 60;
            _dgvCustomers.Columns["TotalSpent"]!.FillWeight = 100;
            _dgvCustomers.Columns["Tier"]!.FillWeight = 75;

            _dgvCustomers.Columns["ShoppingPoints"]!.DefaultCellStyle.Format = "N0";
            _dgvCustomers.Columns["ShoppingPoints"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _dgvCustomers.Columns["TotalSpent"]!.DefaultCellStyle.Format = "N0";
            _dgvCustomers.Columns["TotalSpent"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void BindEvents()
        {
            _txtSearch.TextChanged += (_, _) => RenderCustomers(_selectedCustomer?.Id);
            _btnRefresh.Click += (_, _) => LoadCustomers(_selectedCustomer?.Id);
            _btnFindPhone.Click += (_, _) => FindByPhone();
            _txtFindPhone.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    FindByPhone();
                }
            };

            _dgvCustomers.SelectionChanged += (_, _) =>
            {
                if (!_isRendering)
                    SyncFromSelectedRow();
            };

            _btnNew.Click += (_, _) => EnterAddMode();
            _btnCreate.Click += (_, _) => CreateCustomer();
            _btnUpdate.Click += (_, _) => UpdateCustomer();
            _btnAdjustPoints.Click += (_, _) => AdjustPoints();
        }

        private void ApplyRolePermissions()
        {
            bool isManager = _session.IsManagement;
            _numPointDelta.Enabled = isManager;
            _lblAdjustHint.Text = isManager
                ? "Nhập số dương để cộng điểm, số âm để trừ điểm (điểm sau điều chỉnh không được < 0)."
                : "Tài khoản Thu ngân không có quyền điều chỉnh điểm thủ công (BR12).";
        }

        private void LoadCustomers(string? selectCustomerId = null)
        {
            try
            {
                _allCustomers = _customerService.GetAllCustomers();
                RenderCustomers(selectCustomerId);
            }
            catch (Exception ex)
            {
                ShowError("Không tải được danh sách khách hàng:\n" + ex.Message);
            }
        }

        private void RenderCustomers(string? selectCustomerId = null)
        {
            string keyword = _txtSearch.Text.Trim();
            var filtered = string.IsNullOrEmpty(keyword)
                ? _allCustomers
                : _allCustomers.Where(c =>
                    c.Id.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || c.FullName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || c.PhoneNumber.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || c.Address.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();

            _isRendering = true;
            try
            {
                _dgvCustomers.Rows.Clear();
                DataGridViewRow? targetRow = null;

                foreach (var c in filtered)
                {
                    int idx = _dgvCustomers.Rows.Add(
                        c.Id, c.FullName, c.PhoneNumber, c.Address,
                        c.ShoppingPoints, c.TotalSpent, c.Tier.ToString());
                    var row = _dgvCustomers.Rows[idx];
                    row.Tag = c;

                    if (selectCustomerId != null && string.Equals(c.Id, selectCustomerId, StringComparison.OrdinalIgnoreCase))
                        targetRow = row;
                }

                _lblCount.Text = $"Hiển thị: {filtered.Count} / {_allCustomers.Count} khách hàng";

                if (targetRow != null)
                {
                    targetRow.Selected = true;
                    _dgvCustomers.CurrentCell = targetRow.Cells[0];
                }
                else
                {
                    _dgvCustomers.ClearSelection();
                }
            }
            finally
            {
                _isRendering = false;
            }

            if (selectCustomerId != null && _dgvCustomers.CurrentRow?.Tag is Customer)
                SyncFromSelectedRow();
        }

        private void SyncFromSelectedRow()
        {
            if (_dgvCustomers.CurrentRow?.Tag is not Customer c)
                return;

            _selectedCustomer = c;
            _txtCustomerId.Text = c.Id;
            _txtCustomerId.ReadOnly = true;
            _txtFullName.Text = c.FullName;
            _txtPhone.Text = c.PhoneNumber;
            _txtAddress.Text = c.Address;
            _lblPoints.Text = $"{c.ShoppingPoints:N0}";
            _lblTotalSpent.Text = $"{c.TotalSpent:N0} đ";
            _lblTier.Text = c.Tier.ToString();

            _btnCreate.Enabled = false;
            _btnUpdate.Enabled = true;
            _btnAdjustPoints.Enabled = _session.IsManagement;
        }

        private void EnterAddMode()
        {
            _selectedCustomer = null;
            _isRendering = true;
            _dgvCustomers.ClearSelection();
            _isRendering = false;

            _txtCustomerId.ReadOnly = false;
            _txtCustomerId.Text = GenerateNextCustomerId();
            _txtFullName.Clear();
            _txtPhone.Clear();
            _txtAddress.Clear();
            _lblPoints.Text = "0";
            _lblTotalSpent.Text = "0 đ";
            _lblTier.Text = CustomerTier.Standard.ToString();
            _numPointDelta.Value = 0;

            _btnCreate.Enabled = true;
            _btnUpdate.Enabled = false;
            _btnAdjustPoints.Enabled = false;
            _txtFullName.Focus();
        }

        private string GenerateNextCustomerId()
        {
            int max = 0;
            foreach (var c in _allCustomers)
            {
                if (c.Id.Length > 2
                    && c.Id.StartsWith("KH", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(c.Id.Substring(2), out int num)
                    && num > max)
                {
                    max = num;
                }
            }
            return $"KH{max + 1:D2}";
        }

        private void FindByPhone()
        {
            try
            {
                Customer? found = _customerService.FindByPhone(_txtFindPhone.Text);
                if (found == null)
                {
                    ShowError($"Không tìm thấy khách hàng có SĐT '{_txtFindPhone.Text.Trim()}'.");
                    return;
                }

                _txtSearch.Clear();
                LoadCustomers(found.Id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void CreateCustomer()
        {
            try
            {
                string id = _txtCustomerId.Text.Trim();
                if (string.IsNullOrWhiteSpace(id))
                {
                    ShowError("Vui lòng nhập mã khách hàng (ví dụ: KH03).");
                    return;
                }

                var newCustomer = new Customer(
                    id,
                    _txtFullName.Text.Trim(),
                    _txtPhone.Text.Trim(),
                    _txtAddress.Text.Trim());

                _customerService.CreateCustomer(newCustomer);
                MessageBox.Show(
                    $"Đã thêm khách hàng '{newCustomer.FullName}' ({newCustomer.Id}).",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadCustomers(newCustomer.Id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void UpdateCustomer()
        {
            if (_selectedCustomer == null)
            {
                ShowError("Vui lòng chọn khách hàng ở bảng bên trái trước khi cập nhật.");
                return;
            }

            try
            {
                var updated = new Customer(
                    _selectedCustomer.Id,
                    _txtFullName.Text.Trim(),
                    _txtPhone.Text.Trim(),
                    _txtAddress.Text.Trim(),
                    _selectedCustomer.ShoppingPoints,
                    _selectedCustomer.TotalSpent);

                _customerService.UpdateCustomer(updated);
                MessageBox.Show(
                    $"Đã cập nhật thông tin khách hàng '{updated.FullName}' ({updated.Id}).",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadCustomers(updated.Id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void AdjustPoints()
        {
            if (_selectedCustomer == null)
            {
                ShowError("Vui lòng chọn khách hàng cần điều chỉnh điểm.");
                return;
            }

            try
            {
                int delta = (int)_numPointDelta.Value;
                _customerService.AdjustPoints(_selectedCustomer.Id, delta);
                MessageBox.Show(
                    $"Đã điều chỉnh {(delta > 0 ? "+" : "")}{delta} điểm cho '{_selectedCustomer.FullName}'.",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                _numPointDelta.Value = 0;
                LoadCustomers(_selectedCustomer.Id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private static void ShowError(string message) =>
            MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}