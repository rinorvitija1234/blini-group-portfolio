using System;
using System.Drawing;
using System.Windows.Forms;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms.Admin
{
    public class SettingsForm : Form
    {
        private readonly UserAccount _currentUser;
        private readonly AuthService _authService = new AuthService();
        private readonly DatabaseMaintenanceService _maintenanceService = new DatabaseMaintenanceService();
        private TextBox _currentPasswordTextBox;
        private TextBox _newPasswordTextBox;
        private TextBox _confirmPasswordTextBox;
        private Label _connectionLabel;

        public SettingsForm(UserAccount currentUser)
        {
            _currentUser = currentUser;
            BuildLayout();
        }

        private void BuildLayout()
        {
            Text = "Konfigurimi dhe mirembajtja";
            StartPosition = FormStartPosition.CenterParent;
            UiHelper.ApplyFormTheme(this);
            Size = new Size(620, 430);
            MinimumSize = new Size(560, 390);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(18);
            root.RowCount = 12;
            root.ColumnCount = 1;
            Controls.Add(root);

            Label title = UiHelper.CreateHeader("Konfigurimi");
            title.ForeColor = UiHelper.AccentColor;
            root.Controls.Add(title, 0, 0);

            _connectionLabel = UiHelper.CreateLabel("Lidhja me databazen: e pakontrolluar");
            root.Controls.Add(_connectionLabel, 0, 1);

            FlowLayoutPanel maintenanceButtons = new FlowLayoutPanel();
            maintenanceButtons.Dock = DockStyle.Top;
            maintenanceButtons.AutoSize = true;
            root.Controls.Add(maintenanceButtons, 0, 2);

            Button testButton = UiHelper.CreateSecondaryButton("Testo lidhjen");
            testButton.Click += delegate { TestConnection(); };
            maintenanceButtons.Controls.Add(testButton);

            Button backupButton = UiHelper.CreateButton("Backup databaze");
            backupButton.Click += delegate { BackupDatabase(); };
            maintenanceButtons.Controls.Add(backupButton);

            root.Controls.Add(UiHelper.CreateHeader("Ndrysho password-in"), 0, 3);
            root.Controls.Add(UiHelper.CreateLabel("Password aktual"), 0, 4);
            _currentPasswordTextBox = UiHelper.CreateTextBox();
            _currentPasswordTextBox.Dock = DockStyle.Top;
            _currentPasswordTextBox.UseSystemPasswordChar = true;
            root.Controls.Add(_currentPasswordTextBox, 0, 5);

            root.Controls.Add(UiHelper.CreateLabel("Password i ri"), 0, 6);
            _newPasswordTextBox = UiHelper.CreateTextBox();
            _newPasswordTextBox.Dock = DockStyle.Top;
            _newPasswordTextBox.UseSystemPasswordChar = true;
            root.Controls.Add(_newPasswordTextBox, 0, 7);

            root.Controls.Add(UiHelper.CreateLabel("Konfirmo password-in e ri"), 0, 8);
            _confirmPasswordTextBox = UiHelper.CreateTextBox();
            _confirmPasswordTextBox.Dock = DockStyle.Top;
            _confirmPasswordTextBox.UseSystemPasswordChar = true;
            root.Controls.Add(_confirmPasswordTextBox, 0, 9);

            Button changePasswordButton = UiHelper.CreateButton("Ruaj password-in");
            changePasswordButton.Dock = DockStyle.Top;
            changePasswordButton.Click += delegate { ChangePassword(); };
            root.Controls.Add(changePasswordButton, 0, 10);
        }

        private void TestConnection()
        {
            try
            {
                _connectionLabel.Text = _maintenanceService.TestConnection()
                    ? "Lidhja me databazen: OK"
                    : "Lidhja me databazen: problem";
                _connectionLabel.ForeColor = UiHelper.AccentColor;
            }
            catch (Exception ex)
            {
                _connectionLabel.Text = "Lidhja me databazen: problem";
                _connectionLabel.ForeColor = UiHelper.DangerColor;
                MessageBox.Show(ex.Message, "Databaza", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BackupDatabase()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Zgjidh folderin ku do te ruhet backup-i";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    string path = _maintenanceService.BackupDatabase(dialog.SelectedPath);
                    MessageBox.Show("Backup u krijua me sukses:\n" + path, "Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Backup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ChangePassword()
        {
            if (string.IsNullOrWhiteSpace(_newPasswordTextBox.Text) || _newPasswordTextBox.Text.Length < 6)
            {
                MessageBox.Show("Password-i i ri duhet te kete se paku 6 karaktere.", "Password", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_newPasswordTextBox.Text != _confirmPasswordTextBox.Text)
            {
                MessageBox.Show("Konfirmimi nuk perputhet.", "Password", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _authService.ChangePassword(_currentUser.UserId, _currentPasswordTextBox.Text, _newPasswordTextBox.Text);
                _currentPasswordTextBox.Clear();
                _newPasswordTextBox.Clear();
                _confirmPasswordTextBox.Clear();
                MessageBox.Show("Password-i u ndryshua me sukses.", "Password", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Password", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
