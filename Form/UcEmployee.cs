using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SupermarketManagementSystem.Forms
{
    public class UcEmployee : UserControl
    {
        private readonly EmployeeService _employeeService;
        private List<Employee> _allEmployees = new();
        private Employee? _selectedEmployee;
        private bool _isRendering;

        private readonly TextBox _txtSearch = new() { Width = 240, PlaceholderText = "Tìm mã NV, họ tên, SĐT, CCCD..." };
        private readonly CheckBox _chkOnlyWorking = new() { Text = "Chỉ hiện đang làm việc", AutoSize = true };
        private readonly Button _btnRefresh = new() { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly DataGridView _dgvEmployees = CreateReadOnlyGrid();
        private readonly Label _lblCount = new() { AutoSize = true, ForeColor = Color.FromArgb(30, 64, 175) };

        private readonly TextBox _txtId = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtFullName = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtPhone = new() { Dock = DockStyle.Fill };
        private readonly TextBox _txtAddress = new() { Dock = DockStyle.Fill };
        private readonly DateTimePicker _dtpBirthday = new() { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill, Value = new DateTime(2000, 1, 1) };
        private readonly ComboBox _cmbGender = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox _txtIdentification = new() { Dock = DockStyle.Fill };
        private readonly ComboBox _cmbRole = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown _numSalary = new() { Minimum = 0, Maximum = 500000000m, DecimalPlaces = 0, ThousandsSeparator = true, Dock = DockStyle.Fill };
        private readonly Label _lblStatus = new() { AutoSize = true, Text = "Đang làm việc" };

        private readonly Button _btnNew = new() { Text = "Làm mới / Thêm mới", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        private readonly Button _btnAdd = new() { Text = "Thêm nhân viên", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(22, 163, 74), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        private readonly Button _btnUpdate = new() { Text = "Cập nhật", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false };
        private readonly Button _btnResign = new() { Text = "Cho nghỉ việc", AutoSize = true, Padding = new Padding(10, 4, 10, 4), BackColor = Color.FromArgb(220, 38, 38), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Enabled = false };

        private sealed record GenderOption(GenderType Value, string Label) { public override string ToString() => Label; }
        private sealed record RoleOption(EmployeeRole Value, string Label) { public override string ToString() => Label; }

        public UcEmployee(EmployeeService employeeService)
        {
            _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.WhiteSmoke;
            Padding = new Padding(12);

            _cmbGender.Items.AddRange(new object[]
            {
                new GenderOption(GenderType.Male, "Nam (Male)"),
                new GenderOption(GenderType.Female, "Nữ (Female)"),
                new GenderOption(GenderType.Other, "Khác (Other)")
            });
            _cmbGender.SelectedIndex = 0;

            _cmbRole.Items.AddRange(new object[]
            {
                new RoleOption(EmployeeRole.Manager, "Quản lý (Manager)"),
                new RoleOption(EmployeeRole.Cashier, "Thu ngân (Cashier)"),
                new RoleOption(EmployeeRole.WarehouseStaff, "Nhân viên kho (WarehouseStaff)")
            });
            _cmbRole.SelectedIndex = 1;

            BuildLayout();
            ConfigureGrid();
            BindEvents();

            ResumeLayout(false);
            PerformLayout();

            Load += (_, _) =>
            {
                LoadEmployees();
                EnterAddMode();
            };
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));

            var leftGroup = new GroupBox { Text = "Danh sách nhân viên", Dock = DockStyle.Fill, Padding = new Padding(10) };
            var leftLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true, Margin = new Padding(0, 0, 0, 8) };
            bar.Controls.Add(_txtSearch);
            bar.Controls.Add(_chkOnlyWorking);
            bar.Controls.Add(_btnRefresh);

            _lblCount.Font = new Font(Font, FontStyle.Bold);
            _lblCount.Margin = new Padding(0, 6, 0, 0);

            leftLayout.Controls.Add(bar, 0, 0);
            leftLayout.Controls.Add(_dgvEmployees, 0, 1);
            leftLayout.Controls.Add(_lblCount, 0, 2);
            leftGroup.Controls.Add(leftLayout);

            var scrollHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8, 0, 0, 0) };
            var rightGroup = new GroupBox { Text = "Thông tin nhân viên", Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(10) };
            var form = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 12, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            form.Controls.Add(MakeLabel("Mã NV:"), 0, 0); form.Controls.Add(_txtId, 1, 0);
            form.Controls.Add(MakeLabel("Họ và tên:"), 0, 1); form.Controls.Add(_txtFullName, 1, 1);
            form.Controls.Add(MakeLabel("SĐT:"), 0, 2); form.Controls.Add(_txtPhone, 1, 2);
            form.Controls.Add(MakeLabel("Địa chỉ:"), 0, 3); form.Controls.Add(_txtAddress, 1, 3);
            form.Controls.Add(MakeLabel("Ngày sinh:"), 0, 4); form.Controls.Add(_dtpBirthday, 1, 4);
            form.Controls.Add(MakeLabel("Giới tính:"), 0, 5); form.Controls.Add(_cmbGender, 1, 5);
            form.Controls.Add(MakeLabel("CCCD / CMND:"), 0, 6); form.Controls.Add(_txtIdentification, 1, 6);
            form.Controls.Add(MakeLabel("Chức vụ:"), 0, 7); form.Controls.Add(_cmbRole, 1, 7);
            form.Controls.Add(MakeLabel("Lương cơ bản:"), 0, 8); form.Controls.Add(_numSalary, 1, 8);
            _lblStatus.Font = new Font(Font, FontStyle.Bold);
            form.Controls.Add(MakeLabel("Trạng thái:"), 0, 9); form.Controls.Add(_lblStatus, 1, 9);

            var note = new Label
            {
                Text = "Lưu ý: Số CCCD/CMND đồng thời là mật khẩu đăng nhập hệ thống (UC01). Không thể tự khóa tài khoản đang dùng hoặc Quản lý cuối cùng.",
                AutoSize = true,
                ForeColor = Color.DimGray,
                Margin = new Padding(0, 6, 0, 8)
            };
            form.SetColumnSpan(note, 2);
            form.Controls.Add(note, 0, 10);

            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            actions.Controls.AddRange(new Control[] { _btnNew, _btnAdd, _btnUpdate, _btnResign });
            form.SetColumnSpan(actions, 2);
            form.Controls.Add(actions, 0, 11);

            rightGroup.Controls.Add(form);
            scrollHost.Controls.Add(rightGroup);

            root.Controls.Add(leftGroup, 0, 0);
            root.Controls.Add(scrollHost, 1, 0);
            Controls.Add(root);
        }

        private static Label MakeLabel(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 5, 8, 5)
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
            _dgvEmployees.Columns.Add("Id", "Mã NV");
            _dgvEmployees.Columns.Add("FullName", "Họ và tên");
            _dgvEmployees.Columns.Add("Phone", "SĐT");
            _dgvEmployees.Columns.Add("Role", "Chức vụ");
            _dgvEmployees.Columns.Add("Salary", "Lương cơ bản");
            _dgvEmployees.Columns.Add("Status", "Trạng thái");
            _dgvEmployees.Columns["Salary"]!.DefaultCellStyle.Format = "N0";
            _dgvEmployees.Columns["Salary"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void BindEvents()
        {
            _txtSearch.TextChanged += (_, _) => RenderEmployees(_selectedEmployee?.Id);
            _chkOnlyWorking.CheckedChanged += (_, _) => RenderEmployees(_selectedEmployee?.Id);
            _btnRefresh.Click += (_, _) => LoadEmployees(_selectedEmployee?.Id);
            _dgvEmployees.SelectionChanged += (_, _) => { if (!_isRendering) SyncFromRow(); };

            _btnNew.Click += (_, _) => EnterAddMode();
            _btnAdd.Click += (_, _) => AddEmployee();
            _btnUpdate.Click += (_, _) => UpdateEmployee();
            _btnResign.Click += (_, _) => ResignEmployee();
        }

        private void LoadEmployees(string? selectId = null)
        {
            try
            {
                _allEmployees = _employeeService.GetAllEmployees();
                RenderEmployees(selectId);
            }
            catch (Exception ex)
            {
                ShowError("Không tải được danh sách nhân viên:\n" + ex.Message);
            }
        }

        private void RenderEmployees(string? selectId = null)
        {
            string kw = _txtSearch.Text.Trim();
            var filtered = _allEmployees
                .Where(e => !_chkOnlyWorking.Checked || e.IsWorking)
                .Where(e => string.IsNullOrEmpty(kw)
                    || e.Id.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || e.FullName.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || e.PhoneNumber.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || e.Identification.Contains(kw, StringComparison.OrdinalIgnoreCase))
                .ToList();

            _isRendering = true;
            try
            {
                _dgvEmployees.Rows.Clear();
                DataGridViewRow? targetRow = null;
                foreach (var e in filtered)
                {
                    int idx = _dgvEmployees.Rows.Add(
                        e.Id, e.FullName, e.PhoneNumber, e.Role.ToString(),
                        e.BaseSalary, e.IsWorking ? "Đang làm" : "Đã nghỉ");
                    var row = _dgvEmployees.Rows[idx];
                    row.Tag = e;
                    if (!e.IsWorking) row.DefaultCellStyle.ForeColor = Color.Gray;
                    if (selectId != null && string.Equals(e.Id, selectId, StringComparison.OrdinalIgnoreCase))
                        targetRow = row;
                }

                _lblCount.Text = $"Hiển thị: {filtered.Count} / {_allEmployees.Count} nhân viên";
                if (targetRow != null)
                {
                    targetRow.Selected = true;
                    _dgvEmployees.CurrentCell = targetRow.Cells[0];
                }
                else
                {
                    _dgvEmployees.ClearSelection();
                }
            }
            finally
            {
                _isRendering = false;
            }

            if (selectId != null && _dgvEmployees.CurrentRow?.Tag is Employee)
                SyncFromRow();
        }

        private void SyncFromRow()
        {
            if (_dgvEmployees.CurrentRow?.Tag is not Employee e) return;
            _selectedEmployee = e;
            _txtId.Text = e.Id;
            _txtId.ReadOnly = true;
            _txtFullName.Text = e.FullName;
            _txtPhone.Text = e.PhoneNumber;
            _txtAddress.Text = e.Address;
            _dtpBirthday.Value = e.Birthday < _dtpBirthday.MinDate ? _dtpBirthday.MinDate : (e.Birthday > _dtpBirthday.MaxDate ? _dtpBirthday.MaxDate : e.Birthday);
            _txtIdentification.Text = e.Identification;
            _numSalary.Value = Math.Clamp(e.BaseSalary, _numSalary.Minimum, _numSalary.Maximum);
            _lblStatus.Text = e.IsWorking ? "Đang làm việc" : "Đã nghỉ việc";
            _lblStatus.ForeColor = e.IsWorking ? Color.FromArgb(21, 128, 61) : Color.Gray;

            for (int i = 0; i < _cmbGender.Items.Count; i++)
                if (_cmbGender.Items[i] is GenderOption g && g.Value == e.Gender)
                    _cmbGender.SelectedIndex = i;

            for (int i = 0; i < _cmbRole.Items.Count; i++)
                if (_cmbRole.Items[i] is RoleOption r && r.Value == e.Role)
                    _cmbRole.SelectedIndex = i;

            _btnAdd.Enabled = false;
            _btnUpdate.Enabled = true;
            _btnResign.Enabled = e.IsWorking;
        }

        private void EnterAddMode()
        {
            _selectedEmployee = null;
            _isRendering = true;
            _dgvEmployees.ClearSelection();
            _isRendering = false;

            int max = 0;
            foreach (var e in _allEmployees)
            {
                if (e.Id.Length > 2
                    && e.Id.StartsWith("NV", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(e.Id.Substring(2), out int num)
                    && num > max)
                {
                    max = num;
                }
            }

            _txtId.ReadOnly = false;
            _txtId.Text = $"NV{max + 1:D2}";
            _txtFullName.Clear();
            _txtPhone.Clear();
            _txtAddress.Clear();
            _dtpBirthday.Value = new DateTime(2000, 1, 1);
            _txtIdentification.Clear();
            _cmbGender.SelectedIndex = 0;
            _cmbRole.SelectedIndex = 1;
            _numSalary.Value = 5000000;
            _lblStatus.Text = "Đang làm việc (mới)";
            _lblStatus.ForeColor = Color.FromArgb(30, 64, 175);

            _btnAdd.Enabled = true;
            _btnUpdate.Enabled = false;
            _btnResign.Enabled = false;
        }

        private void AddEmployee()
        {
            try
            {
                string id = _txtId.Text.Trim();
                var gender = (_cmbGender.SelectedItem as GenderOption)?.Value ?? GenderType.Male;
                var role = (_cmbRole.SelectedItem as RoleOption)?.Value ?? EmployeeRole.Cashier;

                _employeeService.AddEmployee(
                    id, _txtFullName.Text, _txtPhone.Text, _txtAddress.Text,
                    _dtpBirthday.Value.Date, gender, _txtIdentification.Text, role, _numSalary.Value, true);

                MessageBox.Show($"Đã thêm nhân viên '{id}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadEmployees(id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void UpdateEmployee()
        {
            if (_selectedEmployee == null) return;
            try
            {
                var gender = (_cmbGender.SelectedItem as GenderOption)?.Value ?? GenderType.Male;
                var role = (_cmbRole.SelectedItem as RoleOption)?.Value ?? EmployeeRole.Cashier;

                _employeeService.UpdateEmployee(
                    _selectedEmployee.Id, _txtFullName.Text, _txtPhone.Text, _txtAddress.Text,
                    _dtpBirthday.Value.Date, gender, _txtIdentification.Text, role, _numSalary.Value);

                MessageBox.Show($"Đã cập nhật nhân viên '{_selectedEmployee.Id}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadEmployees(_selectedEmployee.Id);
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
        }

        private void ResignEmployee()
        {
            if (_selectedEmployee == null) return;
            var confirm = MessageBox.Show(
                $"Xác nhận cho nhân viên '{_selectedEmployee.FullName}' ({_selectedEmployee.Id}) nghỉ việc?\nTài khoản này sẽ không thể đăng nhập được nữa.",
                "Xác nhận nghỉ việc",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                _employeeService.ResignEmployee(_selectedEmployee.Id);
                MessageBox.Show($"Đã cập nhật trạng thái nghỉ việc cho '{_selectedEmployee.Id}'.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadEmployees(_selectedEmployee.Id);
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