using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms
{
    public class LoginForm : Form
    {
        private readonly AuthService _authService = new AuthService();
        private TextBox _usernameTextBox;
        private TextBox _passwordTextBox;

        public LoginForm()
        {
            BuildLayout();
        }

        private void BuildLayout()
        {
            Text = "Hospital Management System - Login";
            StartPosition = FormStartPosition.CenterScreen;
            UiHelper.ApplyFormTheme(this);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ClientSize = new Size(430, 300);

            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.BackColor = UiHelper.PanelBackColor;
            panel.Padding = new Padding(30);
            panel.RowCount = 8;
            panel.ColumnCount = 1;

            Label title = UiHelper.CreateHeader("Hospital Management System");
            title.ForeColor = UiHelper.AccentColor;
            panel.Controls.Add(title, 0, 0);

            Label subtitle = UiHelper.CreateLabel("Login per Admin, Doctor, Receptionist dhe Nurse.");
            subtitle.ForeColor = UiHelper.MutedTextColor;
            panel.Controls.Add(subtitle, 0, 1);

            panel.Controls.Add(UiHelper.CreateLabel("Username"), 0, 2);
            _usernameTextBox = UiHelper.CreateTextBox();
            panel.Controls.Add(_usernameTextBox, 0, 3);

            panel.Controls.Add(UiHelper.CreateLabel("Password"), 0, 4);
            _passwordTextBox = UiHelper.CreateTextBox();
            _passwordTextBox.UseSystemPasswordChar = true;
            panel.Controls.Add(_passwordTextBox, 0, 5);

            Button loginButton = UiHelper.CreateButton("Login");
            loginButton.Click += delegate { Login(); };
            panel.Controls.Add(loginButton, 0, 6);
            AcceptButton = loginButton;

            Label help = UiHelper.CreateLabel("Demo: admin/admin123, doctor/doctor123, reception/reception123, nurse/nurse123");
            help.ForeColor = UiHelper.MutedTextColor;
            help.MaximumSize = new Size(340, 0);
            panel.Controls.Add(help, 0, 7);
            Controls.Add(panel);
        }

        private void Login()
        {
            try
            {
                UserAccount account = _authService.Login(_usernameTextBox.Text.Trim(), _passwordTextBox.Text);
                if (account == null)
                {
                    MessageBox.Show("Username ose password nuk eshte i sakte.", "Login", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Hide();
                using (MainForm form = new MainForm(account))
                {
                    form.ShowDialog(this);
                }

                Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Kontrollo SQL Server dhe ekzekuto CreateDatabase.sql.\n\n" + ex.Message, "Connection error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
