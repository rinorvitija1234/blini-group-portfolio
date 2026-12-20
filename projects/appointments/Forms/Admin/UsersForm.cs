using System;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Admin
{
    public class UsersForm : Form
    {
        private readonly UserService _service = new UserService();
        private readonly BindingSource _binding = new BindingSource();
        private DataGridView _grid;
        private TextBox _username;
        private TextBox _fullName;
        private TextBox _password;
        private ComboBox _role;
        private ComboBox _status;
        private int _currentId;

        public UsersForm()
        {
            Text = "Users";
            Width = 900;
            Height = 550;
            UiHelper.ApplyFormTheme(this);

            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 520 };
            _grid = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(_grid);
            _grid.SelectionChanged += delegate { BindSelection(); };
            split.Panel1.Controls.Add(_grid);

            FlowLayoutPanel form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
            form.Controls.Add(UiHelper.CreateHeader("System User"));
            form.Controls.Add(UiHelper.CreateLabel("Username"));
            _username = UiHelper.CreateTextBox(); _username.Width = 220; form.Controls.Add(_username);
            form.Controls.Add(UiHelper.CreateLabel("Full Name"));
            _fullName = UiHelper.CreateTextBox(); _fullName.Width = 220; form.Controls.Add(_fullName);
            form.Controls.Add(UiHelper.CreateLabel("Password"));
            _password = UiHelper.CreateTextBox(); _password.Width = 220; form.Controls.Add(_password);
            form.Controls.Add(UiHelper.CreateLabel("Role"));
            _role = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            _role.Items.AddRange(new object[] { "Admin", "Doctor", "Receptionist", "Nurse" });
            form.Controls.Add(_role);
            form.Controls.Add(UiHelper.CreateLabel("Status"));
            _status = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            _status.Items.AddRange(new object[] { "Active", "Inactive" });
            form.Controls.Add(_status);
            Button save = UiHelper.CreateButton("Save"); save.Click += delegate { Save(); }; form.Controls.Add(save);
            split.Panel2.Controls.Add(form);
            Controls.Add(split);
            LoadUsers();
        }

        private void LoadUsers()
        {
            _binding.DataSource = _service.GetAll();
            _grid.DataSource = _binding;
        }

        private void BindSelection()
        {
            UserAccount item = _binding.Current as UserAccount;
            if (item == null) return;
            _currentId = item.UserID;
            _username.Text = item.Username;
            _fullName.Text = item.FullName;
            _role.SelectedItem = item.Role;
            _status.SelectedItem = item.Status;
            _password.Clear();
        }

        private void Save()
        {
            _service.Save(new UserAccount
            {
                UserID = _currentId,
                Username = _username.Text.Trim(),
                FullName = _fullName.Text.Trim(),
                Role = _role.Text,
                Status = _status.Text
            }, _password.Text);
            LoadUsers();
        }
    }
}
