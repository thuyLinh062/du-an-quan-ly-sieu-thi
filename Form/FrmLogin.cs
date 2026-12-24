using System;
using System.Drawing;
using System.Windows.Forms;
using SupermarketManagementSystem.Services;

namespace SupermarketManagementSystem.Forms
{
    public class FrmLogin : Form
    {
        private readonly AuthService _authService;
        private readonly Func<ISessionContext, FrmMainDashboard> _dashboardFactory;
        private readonly TextBox _txtEmpId = new()
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 12)
        };
        private readonly TextBox _txtPassword = new()
        {
            Dock = DockStyle.Fill,
            UseSystemPasswordChar = true,
            Margin = new Padding(0, 4, 0, 16)
        };
        private readonly Button _btnLogin = new()
        {
            Text = "Đăng nhập",
            Dock = DockStyle.Fill,
            MinimumSize = new Size(0, 38),
            Margin = new Padding(0, 0, 0, 10)
        };
        private readonly Label _lblError = new()
        {
            ForeColor = Color.Red,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 0, 0)
        };

        public FrmLogin(AuthService authService, Func<ISessionContext, FrmMainDashboard> dashboardFactory)
        {
            _authService = authService;
            _dashboardFactory = dashboardFactory;

            SuspendLayout();

            Text = "Đăng nhập - Quản lý Siêu thị Mini";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6,
                Padding = new Padding(32, 24, 32, 20)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            layout.Controls.Add(new Label { Text = "Mã nhân viên:", AutoSize = true, Margin = new Padding(0) }, 0, 0);
            layout.Controls.Add(_txtEmpId, 0, 1);
            layout.Controls.Add(new Label { Text = "Mật khẩu / CCCD:", AutoSize = true, Margin = new Padding(0) }, 0, 2);
            layout.Controls.Add(_txtPassword, 0, 3);
            layout.Controls.Add(_btnLogin, 0, 4);
            layout.Controls.Add(_lblError, 0, 5);

            Controls.Add(layout);

            _btnLogin.Click += BtnLogin_Click;
            AcceptButton = _btnLogin;

            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(380, 300);

            ResumeLayout(false);
            PerformLayout();
        }

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            try
            {
                _lblError.Text = "";
                var session = _authService.Login(_txtEmpId.Text, _txtPassword.Text);
                Hide();
                using var dashboard = _dashboardFactory(session);
                dashboard.ShowDialog();
                _txtPassword.Clear();
                Show();
            }
            catch (Exception ex)
            {
                _lblError.Text = ex.Message;
                MessageBox.Show(
                    ex.Message,
                    "Đăng nhập không thành công",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
    }
}