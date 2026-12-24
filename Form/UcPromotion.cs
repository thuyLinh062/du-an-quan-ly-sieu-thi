using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SupermarketManagementSystem.Services;

namespace SupermarketManagementSystem.Forms
{
    public class UcPromotion : UserControl
    {
        private readonly ISessionContext _session;
        private readonly PromotionService _promotionService;

        private List<Promotion> _allPromotions = new();
        private Promotion? _selectedPromo;
        private bool _isRendering;

        // Cột trái: danh sách khuyến mãi
        private readonly TextBox _txtSearch = new()
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Tìm theo mã hoặc tên chương trình khuyến mãi..."
        };
        private readonly Button _btnRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvPromotions = CreateReadOnlyGrid();
        private readonly Label _lblCount = new() { AutoSize = true, ForeColor = Color.FromArgb(30, 64, 175), Text = "Tổng: 0 chương trình" };

        // Cột phải: thông tin khuyến mãi
        private readonly Label _lblRoleNote = new() { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(0, 0, 0, 6) };
        private readonly TextBox _txtPromoId = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtName = new() { Dock = DockStyle.Fill };
        private readonly NumericUpDown _numDiscount = new()
        {
            Minimum = 0m,
            Maximum = 100m,
            DecimalPlaces = 2,
            Value = 10m,
            Dock = DockStyle.Fill
        };
        private readonly NumericUpDown _numMinAmount = new()
        {
            Minimum = 0m,
            Maximum = 1000000000m,
            DecimalPlaces = 0,
            ThousandsSeparator = true,
            Value = 0m,
            Dock = DockStyle.Fill
        };
        private readonly DateTimePicker _dtpStart = new() { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
        private readonly DateTimePicker _dtpEnd = new() { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
        private readonly CheckBox _chkIsActive = new() { Text = "Đang kích hoạt", AutoSize = true, Checked = true };

        private readonly Button _btnNew = new() { Text = "Làm mới / Thêm mới", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        private readonly Button _btnCreate = new()
        {
            Text = "Tạo mã KM",
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            BackColor = Color.FromArgb(22, 163, 74),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        private readonly Button _btnUpdate = new()
        {
            Text = "Cập nhật",
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Enabled = false
        };
        private readonly Button _btnActivate = new()
        {
            Text = "Kích hoạt",
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Enabled = false
        };
        private readonly Button _btnDeactivate = new()
        {
            Text = "Vô hiệu hóa",
            AutoSize = true,
            Padding = new Padding(8, 4, 8, 4),
            Enabled = false
        };

        // Khung kiểm tra mã khuyến mãi (BR04 - Thu ngân & Quản lý)
        private readonly TextBox _txtCheckCode = new() { Dock = DockStyle.Fill, PlaceholderText = "Ví dụ: KM10" };
        private readonly NumericUpDown _numCheckAmount = new()
        {
            Minimum = 0m,
            Maximum = 1000000000m,
            DecimalPlaces = 0,
            ThousandsSeparator = true,
            Value = 100000m,
            Dock = DockStyle.Fill
        };
        private readonly Button _btnCheckPromo = new()
        {
            Text = "Kiểm tra mã",
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4)
        };
        private readonly Label _lblCheckResult = new() { AutoSize = true, Margin = new Padding(0, 6, 0, 0) };

        public UcPromotion(ISessionContext session, PromotionService promotionService)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _promotionService = promotionService ?? throw new ArgumentNullException(nameof(promotionService));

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
                LoadPromotions();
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
                Text = "Danh sách chương trình khuyến mãi",
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var searchBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8)
            };
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            searchBar.Controls.Add(_txtSearch, 0, 0);
            searchBar.Controls.Add(_btnRefresh, 1, 0);

            _lblCount.Font = new Font(Font, FontStyle.Bold);
            _lblCount.Margin = new Padding(0, 6, 0, 0);

            layout.Controls.Add(searchBar, 0, 0);
            layout.Controls.Add(_dgvPromotions, 0, 1);
            layout.Controls.Add(_lblCount, 0, 2);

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

            // Nhóm 1: Thông tin khuyến mãi
            var formGroup = new GroupBox
            {
                Text = "Thông tin chương trình khuyến mãi",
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

            form.SetColumnSpan(_lblRoleNote, 2);
            form.Controls.Add(_lblRoleNote, 0, 0);

            form.Controls.Add(MakeLabel("Mã KM:"), 0, 1);
            form.Controls.Add(_txtPromoId, 1, 1);

            form.Controls.Add(MakeLabel("Tên chương trình:"), 0, 2);
            form.Controls.Add(_txtName, 1, 2);

            form.Controls.Add(MakeLabel("Giảm giá (%):"), 0, 3);
            form.Controls.Add(_numDiscount, 1, 3);

            form.Controls.Add(MakeLabel("Đơn tối thiểu (đ):"), 0, 4);
            form.Controls.Add(_numMinAmount, 1, 4);

            form.Controls.Add(MakeLabel("Từ ngày:"), 0, 5);
            form.Controls.Add(_dtpStart, 1, 5);

            form.Controls.Add(MakeLabel("Đến ngày:"), 0, 6);
            form.Controls.Add(_dtpEnd, 1, 6);

            form.SetColumnSpan(_chkIsActive, 2);
            _chkIsActive.Margin = new Padding(0, 4, 0, 8);
            form.Controls.Add(_chkIsActive, 0, 7);

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = true,
                Margin = new Padding(0)
            };
            actions.Controls.Add(_btnNew);
            actions.Controls.Add(_btnCreate);
            actions.Controls.Add(_btnUpdate);
            actions.Controls.Add(_btnActivate);
            actions.Controls.Add(_btnDeactivate);
            form.SetColumnSpan(actions, 2);
            form.Controls.Add(actions, 0, 8);

            formGroup.Controls.Add(form);

            // Nhóm 2: Kiểm tra nhanh mã khuyến mãi (BR04)
            var checkGroup = new GroupBox
            {
                Text = "Kiểm tra mã khuyến mãi (BR04)",
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(10)
            };

            var checkLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 4,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink
            };
            checkLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            checkLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < 4; i++)
                checkLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            checkLayout.Controls.Add(MakeLabel("Mã cần kiểm tra:"), 0, 0);
            checkLayout.Controls.Add(_txtCheckCode, 1, 0);

            checkLayout.Controls.Add(MakeLabel("Giá trị đơn (đ):"), 0, 1);
            checkLayout.Controls.Add(_numCheckAmount, 1, 1);

            checkLayout.SetColumnSpan(_btnCheckPromo, 2);
            _btnCheckPromo.Margin = new Padding(0, 4, 0, 0);
            checkLayout.Controls.Add(_btnCheckPromo, 0, 2);

            checkLayout.SetColumnSpan(_lblCheckResult, 2);
            checkLayout.Controls.Add(_lblCheckResult, 0, 3);

            checkGroup.Controls.Add(checkLayout);

            stack.Controls.Add(formGroup, 0, 0);
            stack.Controls.Add(checkGroup, 0, 1);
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
            _dgvPromotions.Columns.Add("PromotionId", "Mã KM");
            _dgvPromotions.Columns.Add("Name", "Tên chương trình");
            _dgvPromotions.Columns.Add("DiscountPercent", "Giảm");
            _dgvPromotions.Columns.Add("MinOrderAmount", "Đơn tối thiểu");
            _dgvPromotions.Columns.Add("StartDate", "Từ ngày");
            _dgvPromotions.Columns.Add("EndDate", "Đến ngày");
            _dgvPromotions.Columns.Add("Status", "Trạng thái");

            _dgvPromotions.Columns["PromotionId"]!.FillWeight = 70;
            _dgvPromotions.Columns["Name"]!.FillWeight = 160;
            _dgvPromotions.Columns["DiscountPercent"]!.FillWeight = 55;
            _dgvPromotions.Columns["MinOrderAmount"]!.FillWeight = 90;
            _dgvPromotions.Columns["StartDate"]!.FillWeight = 80;
            _dgvPromotions.Columns["EndDate"]!.FillWeight = 80;
            _dgvPromotions.Columns["Status"]!.FillWeight = 115;

            _dgvPromotions.Columns["DiscountPercent"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _dgvPromotions.Columns["MinOrderAmount"]!.DefaultCellStyle.Format = "N0";
            _dgvPromotions.Columns["MinOrderAmount"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void BindEvents()
        {
            _txtSearch.TextChanged += (_, _) => RenderPromotions(_selectedPromo?.PromotionId);
            _btnRefresh.Click += (_, _) => LoadPromotions(_selectedPromo?.PromotionId);
            _dgvPromotions.SelectionChanged += (_, _) =>
            {
                if (!_isRendering)
                    SyncFromSelectedRow();
            };

            _btnNew.Click += (_, _) => EnterAddMode();
            _btnCreate.Click += (_, _) => CreatePromotion();
            _btnUpdate.Click += (_, _) => UpdatePromotion();
            _btnActivate.Click += (_, _) => SetPromotionStatus(activate: true);
            _btnDeactivate.Click += (_, _) => SetPromotionStatus(activate: false);
            _btnCheckPromo.Click += (_, _) => CheckPromotionCode();
            _txtCheckCode.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    CheckPromotionCode();
                }
            };
        }

        private void ApplyRolePermissions()
        {
            bool isManager = _session.IsManagement;
            _lblRoleNote.Text = isManager
                ? "Quản lý: được tạo, sửa, bật/tắt mã khuyến mãi. Mã tạo mới tự chuyển thành chữ IN HOA."
                : "Chế độ Thu ngân: chỉ xem và kiểm tra mã khuyến mãi (BR12).";

            _txtName.ReadOnly = !isManager;
            _numDiscount.Enabled = isManager;
            _numMinAmount.Enabled = isManager;
            _dtpStart.Enabled = isManager;
            _dtpEnd.Enabled = isManager;
            _chkIsActive.Enabled = isManager;
            _btnNew.Visible = isManager;
            _btnCreate.Visible = isManager;
            _btnUpdate.Visible = isManager;
            _btnActivate.Visible = isManager;
            _btnDeactivate.Visible = isManager;
        }

        private void LoadPromotions(string? selectPromoId = null)
        {
            try
            {
                _allPromotions = _promotionService.GetAllPromotions();
                RenderPromotions(selectPromoId);
            }
            catch (Exception ex)
            {
                ShowError("Không tải được danh sách khuyến mãi:\n" + ex.Message);
            }
        }

        private void RenderPromotions(string? selectPromoId = null)
        {
            string keyword = _txtSearch.Text.Trim();
            var filtered = string.IsNullOrEmpty(keyword)
                ? _allPromotions
                : _allPromotions.Where(p =>
                    p.PromotionId.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || p.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();

            DateTime today = DateTime.Today;
            _isRendering = true;
            try
            {
                _dgvPromotions.Rows.Clear();
                DataGridViewRow? targetRow = null;

                foreach (var p in filtered)
                {
                    string status;
                    if (!p.IsActive) status = "Đã tắt";
                    else if (today > p.EndDate.Date) status = "Hết hạn";
                    else if (today < p.StartDate.Date) status = "Chưa đến hạn";
                    else status = "Đang hiệu lực";

                    int idx = _dgvPromotions.Rows.Add(
                        p.PromotionId,
                        p.Name,
                        $"{p.DiscountPercent:0.##}%",
                        p.MinOrderAmount,
                        p.StartDate.ToString("dd/MM/yyyy"),
                        p.EndDate.ToString("dd/MM/yyyy"),
                        status);

                    var row = _dgvPromotions.Rows[idx];
                    row.Tag = p;

                    if (!p.IsActive)
                        row.DefaultCellStyle.ForeColor = Color.Gray;
                    else if (today > p.EndDate.Date)
                        row.DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
                    else if (today >= p.StartDate.Date)
                        row.DefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244);

                    if (selectPromoId != null && string.Equals(p.PromotionId, selectPromoId, StringComparison.OrdinalIgnoreCase))
                        targetRow = row;
                }

                _lblCount.Text = $"Hiển thị: {filtered.Count} / {_allPromotions.Count} chương trình";

                if (targetRow != null)
                {
                    targetRow.Selected = true;
                    _dgvPromotions.CurrentCell = targetRow.Cells[0];
                }
                else
                {
                    _dgvPromotions.ClearSelection();
                }
            }
            finally
            {
                _isRendering = false;
            }

            if (selectPromoId != null && _dgvPromotions.CurrentRow?.Tag is Promotion)
                SyncFromSelectedRow();
        }

        private void SyncFromSelectedRow()
        {
            if (_dgvPromotions.CurrentRow?.Tag is not Promotion p)
                return;

            _selectedPromo = p;
            _txtPromoId.Text = p.PromotionId;
            _txtPromoId.ReadOnly = true;
            _txtName.Text = p.Name;
            _numDiscount.Value = Math.Clamp((decimal)p.DiscountPercent, _numDiscount.Minimum, _numDiscount.Maximum);
            _numMinAmount.Value = Math.Clamp(p.MinOrderAmount, _numMinAmount.Minimum, _numMinAmount.Maximum);
            _dtpStart.Value = p.StartDate.Date;
            _dtpEnd.Value = p.EndDate.Date;
            _chkIsActive.Checked = p.IsActive;
            _txtCheckCode.Text = p.PromotionId;

            bool isManager = _session.IsManagement;
            _btnCreate.Enabled = false;
            _btnUpdate.Enabled = isManager;
            _btnActivate.Enabled = isManager && !p.IsActive;
            _btnDeactivate.Enabled = isManager && p.IsActive;
        }

        private void EnterAddMode()
        {
            _selectedPromo = null;
            _isRendering = true;
            _dgvPromotions.ClearSelection();
            _isRendering = false;

            _txtPromoId.ReadOnly = !_session.IsManagement;
            _txtPromoId.Clear();
            _txtName.Clear();
            _numDiscount.Value = 10m;
            _numMinAmount.Value = 0m;
            _dtpStart.Value = DateTime.Today;
            _dtpEnd.Value = DateTime.Today.AddDays(30);
            _chkIsActive.Checked = true;

            _btnCreate.Enabled = _session.IsManagement;
            _btnUpdate.Enabled = false;
            _btnActivate.Enabled = false;
            _btnDeactivate.Enabled = false;

            if (_session.IsManagement)
                _txtPromoId.Focus();
        }

        private void CreatePromotion()
        {
            try
            {
                string id = _txtPromoId.Text.Trim().ToUpper();
                if (string.IsNullOrWhiteSpace(id))
                {
                    ShowError("Vui lòng nhập mã khuyến mãi.");
                    return;
                }

                var promo = BuildPromotionFromForm(id);
                _promotionService.CreatePromotion(promo);
                MessageBox.Show(
                    $"Đã tạo mã khuyến mãi '{id}'.",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadPromotions(id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void UpdatePromotion()
        {
            if (_selectedPromo == null)
            {
                ShowError("Vui lòng chọn chương trình khuyến mãi ở bảng bên trái trước khi cập nhật.");
                return;
            }

            try
            {
                var promo = BuildPromotionFromForm(_selectedPromo.PromotionId);
                _promotionService.UpdatePromotion(promo);
                MessageBox.Show(
                    $"Đã cập nhật chương trình '{promo.PromotionId}'.",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadPromotions(promo.PromotionId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void SetPromotionStatus(bool activate)
        {
            if (_selectedPromo == null)
            {
                ShowError("Vui lòng chọn chương trình khuyến mãi cần thay đổi trạng thái.");
                return;
            }

            try
            {
                if (activate)
                    _promotionService.ActivatePromotion(_selectedPromo.PromotionId);
                else
                    _promotionService.DeactivatePromotion(_selectedPromo.PromotionId);

                MessageBox.Show(
                    $"Đã {(activate ? "kích hoạt" : "vô hiệu hóa")} mã '{_selectedPromo.PromotionId}'.",
                    "Thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadPromotions(_selectedPromo.PromotionId);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private Promotion BuildPromotionFromForm(string id)
        {
            DateTime startDate = _dtpStart.Value.Date;
            DateTime endDate = _dtpEnd.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);

            return new Promotion(
                id,
                _txtName.Text.Trim(),
                (double)_numDiscount.Value,
                _numMinAmount.Value,
                startDate,
                endDate,
                _chkIsActive.Checked);
        }

        private void CheckPromotionCode()
        {
            try
            {
                decimal orderAmount = _numCheckAmount.Value;
                Promotion promo = _promotionService.ValidatePromotion(_txtCheckCode.Text, orderAmount);
                decimal discount = promo.CalculateDiscount(orderAmount);

                _lblCheckResult.ForeColor = Color.FromArgb(21, 128, 61);
                _lblCheckResult.Text =
                    $"Hợp lệ! {promo.PromotionId} (-{promo.DiscountPercent:0.##}%)\n" +
                    $"Tiền giảm: {discount:N0} đ | Còn lại: {orderAmount - discount:N0} đ";
            }
            catch (Exception ex)
            {
                _lblCheckResult.ForeColor = Color.FromArgb(185, 28, 28);
                _lblCheckResult.Text = ex.Message;
            }
        }

        private static void ShowError(string message) =>
            MessageBox.Show(message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}