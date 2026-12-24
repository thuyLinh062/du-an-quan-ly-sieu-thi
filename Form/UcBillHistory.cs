using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SupermarketManagementSystem.Forms
{
    public class UcBillHistory : UserControl
    {
        private readonly IBillRepository _billRepository;
        private readonly ICustomerRepository _customerRepository;
        private readonly IEmployeeRepository _employeeRepository;

        private List<Bill> _loadedBills = new();
        private Dictionary<string, string> _customerNames = new(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, string> _employeeNames = new(StringComparer.OrdinalIgnoreCase);
        private bool _isRendering;

        private readonly DateTimePicker _dtpFrom = new()
        {
            Format = DateTimePickerFormat.Short,
            Width = 125,
            Value = DateTime.Today.AddDays(-7)
        };
        private readonly DateTimePicker _dtpTo = new()
        {
            Format = DateTimePickerFormat.Short,
            Width = 125,
            Value = DateTime.Today
        };
        private readonly Button _btnFilter = new() { Text = "Lọc theo ngày", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly Button _btnShowAll = new() { Text = "Xem tất cả", AutoSize = true, Padding = new Padding(8, 3, 8, 3) };
        private readonly TextBox _txtSearch = new()
        {
            Width = 240,
            PlaceholderText = "Tìm mã HĐ, khách hàng, nhân viên..."
        };
        private readonly Label _lblSummary = new()
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(30, 64, 175),
            Text = "Chưa tải dữ liệu.",
            Margin = new Padding(0, 6, 0, 0)
        };

        private readonly DataGridView _dgvBills = CreateReadOnlyGrid();
        private readonly Label _lblDetailHeader = new()
        {
            AutoSize = true,
            Text = "Chọn một hóa đơn ở bảng trên để xem chi tiết.",
            Margin = new Padding(0, 0, 0, 6)
        };
        private readonly DataGridView _dgvItems = CreateReadOnlyGrid();

        public UcBillHistory(
            IBillRepository billRepository,
            ICustomerRepository customerRepository,
            IEmployeeRepository employeeRepository)
        {
            _billRepository = billRepository ?? throw new ArgumentNullException(nameof(billRepository));
            _customerRepository = customerRepository ?? throw new ArgumentNullException(nameof(customerRepository));
            _employeeRepository = employeeRepository ?? throw new ArgumentNullException(nameof(employeeRepository));

            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.WhiteSmoke;
            Padding = new Padding(12);

            BuildLayout();
            ConfigureGrids();
            BindEvents();

            ResumeLayout(false);
            PerformLayout();

            Load += (_, _) => LoadBills(filterByDate: false);
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));

            // Bộ lọc phía trên
            var filterGroup = new GroupBox
            {
                Text = "Tra cứu hóa đơn",
                Dock = DockStyle.Fill,
                AutoSize = true,
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 0, 8)
            };
            var filterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                AutoSize = true
            };
            var filterBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                WrapContents = true,
                Margin = new Padding(0)
            };
            filterBar.Controls.Add(new Label { Text = "Từ ngày:", AutoSize = true, Padding = new Padding(0, 5, 2, 0) });
            filterBar.Controls.Add(_dtpFrom);
            filterBar.Controls.Add(new Label { Text = "Đến ngày:", AutoSize = true, Padding = new Padding(8, 5, 2, 0) });
            filterBar.Controls.Add(_dtpTo);
            filterBar.Controls.Add(_btnFilter);
            filterBar.Controls.Add(_btnShowAll);
            filterBar.Controls.Add(new Label { Text = "Tìm nhanh:", AutoSize = true, Padding = new Padding(8, 5, 2, 0) });
            filterBar.Controls.Add(_txtSearch);

            _lblSummary.Font = new Font(Font, FontStyle.Bold);
            filterLayout.Controls.Add(filterBar, 0, 0);
            filterLayout.Controls.Add(_lblSummary, 0, 1);
            filterGroup.Controls.Add(filterLayout);

            // Danh sách hóa đơn
            var billsGroup = new GroupBox
            {
                Text = "Danh sách hóa đơn (chỉ đọc — hóa đơn đã thanh toán là bất biến, BR13)",
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                Margin = new Padding(0, 0, 0, 8)
            };
            billsGroup.Controls.Add(_dgvBills);

            // Chi tiết mặt hàng trong hóa đơn
            var detailGroup = new GroupBox
            {
                Text = "Chi tiết hóa đơn",
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };
            var detailLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            detailLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _lblDetailHeader.Font = new Font(Font, FontStyle.Bold);
            detailLayout.Controls.Add(_lblDetailHeader, 0, 0);
            detailLayout.Controls.Add(_dgvItems, 0, 1);
            detailGroup.Controls.Add(detailLayout);

            root.Controls.Add(filterGroup, 0, 0);
            root.Controls.Add(billsGroup, 0, 1);
            root.Controls.Add(detailGroup, 0, 2);
            Controls.Add(root);
        }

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

        private void ConfigureGrids()
        {
            _dgvBills.Columns.Add("BillId", "Mã HĐ");
            _dgvBills.Columns.Add("CreatedAt", "Ngày lập");
            _dgvBills.Columns.Add("Employee", "Nhân viên");
            _dgvBills.Columns.Add("Customer", "Khách hàng");
            _dgvBills.Columns.Add("SubTotal", "Tạm tính");
            _dgvBills.Columns.Add("DiscountAmount", "Giảm KM");
            _dgvBills.Columns.Add("PointDiscount", "Giảm điểm");
            _dgvBills.Columns.Add("FinalAmount", "Thành tiền");
            _dgvBills.Columns.Add("PaymentMethod", "Thanh toán");
            _dgvBills.Columns.Add("Status", "Trạng thái");

            _dgvBills.Columns["BillId"]!.FillWeight = 45;
            _dgvBills.Columns["CreatedAt"]!.FillWeight = 115;
            _dgvBills.Columns["Employee"]!.FillWeight = 125;
            _dgvBills.Columns["Customer"]!.FillWeight = 130;
            _dgvBills.Columns["SubTotal"]!.FillWeight = 85;
            _dgvBills.Columns["DiscountAmount"]!.FillWeight = 80;
            _dgvBills.Columns["PointDiscount"]!.FillWeight = 80;
            _dgvBills.Columns["FinalAmount"]!.FillWeight = 90;
            _dgvBills.Columns["PaymentMethod"]!.FillWeight = 105;
            _dgvBills.Columns["Status"]!.FillWeight = 90;

            foreach (string colName in new[] { "SubTotal", "DiscountAmount", "PointDiscount", "FinalAmount" })
            {
                _dgvBills.Columns[colName]!.DefaultCellStyle.Format = "N0";
                _dgvBills.Columns[colName]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            _dgvItems.Columns.Add("ProductId", "Mã SP");
            _dgvItems.Columns.Add("ProductName", "Tên sản phẩm");
            _dgvItems.Columns.Add("Quantity", "SL");
            _dgvItems.Columns.Add("UnitPrice", "Đơn giá");
            _dgvItems.Columns.Add("LineTotal", "Thành tiền");

            _dgvItems.Columns["ProductId"]!.FillWeight = 70;
            _dgvItems.Columns["ProductName"]!.FillWeight = 240;
            _dgvItems.Columns["Quantity"]!.FillWeight = 60;
            _dgvItems.Columns["UnitPrice"]!.FillWeight = 100;
            _dgvItems.Columns["LineTotal"]!.FillWeight = 110;

            _dgvItems.Columns["Quantity"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _dgvItems.Columns["UnitPrice"]!.DefaultCellStyle.Format = "N0";
            _dgvItems.Columns["UnitPrice"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _dgvItems.Columns["LineTotal"]!.DefaultCellStyle.Format = "N0";
            _dgvItems.Columns["LineTotal"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        private void BindEvents()
        {
            _btnFilter.Click += (_, _) => LoadBills(filterByDate: true);
            _btnShowAll.Click += (_, _) => LoadBills(filterByDate: false);
            _txtSearch.TextChanged += (_, _) => RenderBills();
            _dgvBills.SelectionChanged += (_, _) =>
            {
                if (!_isRendering)
                    RenderSelectedBillDetails();
            };
        }

        private void LoadBills(bool filterByDate)
        {
            try
            {
                if (filterByDate && _dtpFrom.Value.Date > _dtpTo.Value.Date)
                {
                    MessageBox.Show(
                        "Ngày bắt đầu không được lớn hơn ngày kết thúc.",
                        "Thông báo",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                RefreshLookupMaps();
                _loadedBills = filterByDate
                    ? _billRepository.GetByDateRange(_dtpFrom.Value.Date, _dtpTo.Value.Date)
                    : _billRepository.GetAll();

                RenderBills();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không tải được lịch sử hóa đơn:\n" + ex.Message,
                    "Thông báo",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void RefreshLookupMaps()
        {
            _customerNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in _customerRepository.GetAll())
            {
                _customerNames[c.Id] = c.FullName;
            }

            _employeeNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in _employeeRepository.GetAll())
            {
                _employeeNames[e.Id] = e.FullName;
            }
        }

        private void RenderBills()
        {
            string keyword = _txtSearch.Text.Trim();
            var filtered = string.IsNullOrEmpty(keyword)
                ? _loadedBills
                : _loadedBills.Where(b =>
                    b.BillId.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || b.EmployeeId.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || ResolveEmployeeName(b.EmployeeId).Contains(keyword, StringComparison.OrdinalIgnoreCase)
                    || (b.CustomerId?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false)
                    || ResolveCustomerName(b.CustomerId).Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();

            _isRendering = true;
            try
            {
                _dgvBills.Rows.Clear();
                foreach (var bill in filtered)
                {
                    string status = bill.IsPaid ? "Đã thanh toán" : "Chưa thanh toán";
                    int idx = _dgvBills.Rows.Add(
                        bill.BillId,
                        bill.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                        ResolveEmployeeName(bill.EmployeeId),
                        ResolveCustomerName(bill.CustomerId),
                        bill.SubTotal,
                        bill.DiscountAmount,
                        bill.PointDiscount,
                        bill.FinalAmount,
                        FormatPaymentMethod(bill.PaymentMethod),
                        status);
                    _dgvBills.Rows[idx].Tag = bill;
                }

                decimal totalAmount = filtered.Where(b => b.IsPaid).Sum(b => b.FinalAmount);
                _lblSummary.Text = $"Hiển thị: {filtered.Count} hóa đơn | Tổng tiền đã thanh toán: {totalAmount:N0} đ";
            }
            finally
            {
                _isRendering = false;
            }

            RenderSelectedBillDetails();
        }

        private void RenderSelectedBillDetails()
        {
            _dgvItems.Rows.Clear();
            if (_dgvBills.CurrentRow?.Tag is not Bill bill)
            {
                _lblDetailHeader.Text = "Chọn một hóa đơn ở bảng trên để xem chi tiết.";
                return;
            }

            string promoText = string.IsNullOrWhiteSpace(bill.PromotionId) ? "Không" : bill.PromotionId;
            _lblDetailHeader.Text =
                $"HĐ #{bill.BillId} | Ngày: {bill.CreatedAt:dd/MM/yyyy HH:mm} | " +
                $"NV: {ResolveEmployeeName(bill.EmployeeId)} | KH: {ResolveCustomerName(bill.CustomerId)} | " +
                $"Mã KM: {promoText} | Điểm dùng: {bill.AppliedPoints} | " +
                $"Thực thu: {bill.FinalAmount:N0} đ ({FormatPaymentMethod(bill.PaymentMethod)})";

            foreach (var item in bill.Items)
            {
                _dgvItems.Rows.Add(
                    item.ProductId,
                    item.ProductName,
                    item.Quantity,
                    item.UnitPrice,
                    item.LineTotal);
            }
        }

        private string ResolveCustomerName(string? customerId)
        {
            if (string.IsNullOrWhiteSpace(customerId))
                return "Khách vãng lai";
            return _customerNames.TryGetValue(customerId, out string? name) ? name : customerId;
        }

        private string ResolveEmployeeName(string employeeId) =>
            _employeeNames.TryGetValue(employeeId, out string? name) ? name : employeeId;

        private static string FormatPaymentMethod(PaymentType method) => method switch
        {
            PaymentType.Cash => "Tiền mặt",
            PaymentType.QRTransfer => "Chuyển khoản QR",
            PaymentType.Card => "Thẻ",
            _ => method.ToString()
        };
    }
}