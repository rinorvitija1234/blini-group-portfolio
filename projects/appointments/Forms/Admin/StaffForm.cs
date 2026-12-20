using System;
using System.Drawing;
using System.Windows.Forms;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms.Admin
{
    public class StaffForm : Form
    {
        private readonly StaffService _staffService = new StaffService();
        private readonly AuthService _authService = new AuthService();
        private DataGridView _staffGrid;
        private DataGridView _scheduleGrid;
        private TextBox _fullNameTextBox;
        private TextBox _phoneTextBox;
        private TextBox _emailTextBox;
        private TextBox _positionTextBox;
        private TextBox _usernameTextBox;
        private TextBox _passwordTextBox;
        private CheckBox _activeCheckBox;
        private ComboBox _scheduleStaffComboBox;
        private DateTimePicker _workDatePicker;
        private DateTimePicker _startTimePicker;
        private DateTimePicker _endTimePicker;
        private TextBox _scheduleNotesTextBox;
        private int _selectedStaffId;
        private int _selectedScheduleId;

        public StaffForm()
        {
            BuildLayout();
            LoadData();
        }

        private void BuildLayout()
        {
            Text = "Menaxhimi i stafit dhe orarit";
            StartPosition = FormStartPosition.CenterParent;
            UiHelper.ApplyFormTheme(this);
            Size = new Size(1100, 650);
            MinimumSize = new Size(950, 580);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 2;
            root.RowCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));

            root.Controls.Add(CreateStaffPanel(), 0, 0);
            root.Controls.Add(CreateSchedulePanel(), 1, 0);
            Controls.Add(root);
        }

        private Control CreateStaffPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.RowCount = 16;
            panel.ColumnCount = 1;
            panel.Padding = new Padding(0, 0, 10, 0);

            panel.Controls.Add(UiHelper.CreateHeader("Stafi"), 0, 0);

            _staffGrid = new DataGridView();
            _staffGrid.Height = 210;
            _staffGrid.Dock = DockStyle.Top;
            UiHelper.ConfigureGrid(_staffGrid);
            _staffGrid.SelectionChanged += delegate { FillStaffFromSelection(); };
            panel.Controls.Add(_staffGrid, 0, 1);

            panel.Controls.Add(UiHelper.CreateLabel("Emri dhe mbiemri"), 0, 2);
            _fullNameTextBox = UiHelper.CreateTextBox();
            _fullNameTextBox.Dock = DockStyle.Top;
            panel.Controls.Add(_fullNameTextBox, 0, 3);

            panel.Controls.Add(UiHelper.CreateLabel("Telefoni"), 0, 4);
            _phoneTextBox = UiHelper.CreateTextBox();
            _phoneTextBox.Dock = DockStyle.Top;
            panel.Controls.Add(_phoneTextBox, 0, 5);

            panel.Controls.Add(UiHelper.CreateLabel("Email"), 0, 6);
            _emailTextBox = UiHelper.CreateTextBox();
            _emailTextBox.Dock = DockStyle.Top;
            panel.Controls.Add(_emailTextBox, 0, 7);

            panel.Controls.Add(UiHelper.CreateLabel("Pozita"), 0, 8);
            _positionTextBox = UiHelper.CreateTextBox();
            _positionTextBox.Dock = DockStyle.Top;
            _positionTextBox.Text = "Waiter";
            panel.Controls.Add(_positionTextBox, 0, 9);

            panel.Controls.Add(UiHelper.CreateLabel("Username per login (opsionale)"), 0, 10);
            _usernameTextBox = UiHelper.CreateTextBox();
            _usernameTextBox.Dock = DockStyle.Top;
            panel.Controls.Add(_usernameTextBox, 0, 11);

            panel.Controls.Add(UiHelper.CreateLabel("Password i ri (vetem kur krijohet/ndryshohet)"), 0, 12);
            _passwordTextBox = UiHelper.CreateTextBox();
            _passwordTextBox.Dock = DockStyle.Top;
            _passwordTextBox.UseSystemPasswordChar = true;
            panel.Controls.Add(_passwordTextBox, 0, 13);

            _activeCheckBox = new CheckBox();
            _activeCheckBox.Text = "Aktiv";
            _activeCheckBox.Checked = true;
            panel.Controls.Add(_activeCheckBox, 0, 14);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Top;
            buttons.AutoSize = true;
            panel.Controls.Add(buttons, 0, 15);

            Button saveButton = UiHelper.CreateButton("Ruaj staf");
            saveButton.Click += delegate { SaveStaff(); };
            buttons.Controls.Add(saveButton);

            Button newButton = UiHelper.CreateSecondaryButton("I ri");
            newButton.Click += delegate { ClearStaffForm(); };
            buttons.Controls.Add(newButton);

            Button deactivateButton = UiHelper.CreateDangerButton("Deaktivizo");
            deactivateButton.Click += delegate { DeactivateStaff(); };
            buttons.Controls.Add(deactivateButton);

            return panel;
        }

        private Control CreateSchedulePanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.RowCount = 14;
            panel.ColumnCount = 1;

            panel.Controls.Add(UiHelper.CreateHeader("Orari i punes"), 0, 0);

            _scheduleGrid = new DataGridView();
            _scheduleGrid.Height = 240;
            _scheduleGrid.Dock = DockStyle.Top;
            UiHelper.ConfigureGrid(_scheduleGrid);
            _scheduleGrid.SelectionChanged += delegate { FillScheduleFromSelection(); };
            panel.Controls.Add(_scheduleGrid, 0, 1);

            panel.Controls.Add(UiHelper.CreateLabel("Punetori"), 0, 2);
            _scheduleStaffComboBox = new ComboBox();
            _scheduleStaffComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _scheduleStaffComboBox.Dock = DockStyle.Top;
            panel.Controls.Add(_scheduleStaffComboBox, 0, 3);

            panel.Controls.Add(UiHelper.CreateLabel("Data"), 0, 4);
            _workDatePicker = new DateTimePicker();
            _workDatePicker.Format = DateTimePickerFormat.Short;
            _workDatePicker.Dock = DockStyle.Top;
            panel.Controls.Add(_workDatePicker, 0, 5);

            panel.Controls.Add(UiHelper.CreateLabel("Fillimi"), 0, 6);
            _startTimePicker = CreateTimePicker(8, 0);
            panel.Controls.Add(_startTimePicker, 0, 7);

            panel.Controls.Add(UiHelper.CreateLabel("Mbarimi"), 0, 8);
            _endTimePicker = CreateTimePicker(16, 0);
            panel.Controls.Add(_endTimePicker, 0, 9);

            panel.Controls.Add(UiHelper.CreateLabel("Shenime"), 0, 10);
            _scheduleNotesTextBox = UiHelper.CreateTextBox();
            _scheduleNotesTextBox.Dock = DockStyle.Top;
            panel.Controls.Add(_scheduleNotesTextBox, 0, 11);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Top;
            buttons.AutoSize = true;
            panel.Controls.Add(buttons, 0, 12);

            Button saveButton = UiHelper.CreateButton("Ruaj orar");
            saveButton.Click += delegate { SaveSchedule(); };
            buttons.Controls.Add(saveButton);

            Button newButton = UiHelper.CreateSecondaryButton("I ri");
            newButton.Click += delegate { ClearScheduleForm(); };
            buttons.Controls.Add(newButton);

            Button deleteButton = UiHelper.CreateDangerButton("Fshi orar");
            deleteButton.Click += delegate { DeleteSchedule(); };
            buttons.Controls.Add(deleteButton);

            return panel;
        }

        private DateTimePicker CreateTimePicker(int hour, int minute)
        {
            DateTimePicker picker = new DateTimePicker();
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "HH:mm";
            picker.ShowUpDown = true;
            picker.Value = DateTime.Today.AddHours(hour).AddMinutes(minute);
            picker.Dock = DockStyle.Top;
            return picker;
        }

        private void LoadData()
        {
            _staffGrid.DataSource = _staffService.GetStaff(false);
            UiHelper.HideColumns(_staffGrid, "StaffId");

            _scheduleStaffComboBox.DataSource = _staffService.GetStaff(true);
            _scheduleStaffComboBox.DisplayMember = "FullName";
            _scheduleStaffComboBox.ValueMember = "StaffId";

            _scheduleGrid.DataSource = _staffService.GetSchedules(null);
            UiHelper.HideColumns(_scheduleGrid, "ScheduleId", "StaffId");
        }

        private void SaveStaff()
        {
            if (string.IsNullOrWhiteSpace(_fullNameTextBox.Text))
            {
                MessageBox.Show("Vendos emrin e stafit.", "Stafi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                StaffMember staff = new StaffMember
                {
                    StaffId = _selectedStaffId,
                    FullName = _fullNameTextBox.Text.Trim(),
                    Phone = _phoneTextBox.Text.Trim(),
                    Email = _emailTextBox.Text.Trim(),
                    Position = string.IsNullOrWhiteSpace(_positionTextBox.Text) ? "Waiter" : _positionTextBox.Text.Trim(),
                    IsActive = _activeCheckBox.Checked
                };

                int staffId = _staffService.SaveStaff(staff);
                _authService.SaveWaiterUser(staffId, staff.FullName, _usernameTextBox.Text.Trim(), _passwordTextBox.Text, staff.IsActive);
                LoadData();
                ClearStaffForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeactivateStaff()
        {
            if (_selectedStaffId == 0)
            {
                return;
            }

            try
            {
                _staffService.DeactivateStaff(_selectedStaffId);
                LoadData();
                ClearStaffForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveSchedule()
        {
            if (_scheduleStaffComboBox.SelectedValue == null)
            {
                MessageBox.Show("Zgjidh punetorin.", "Orari", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            TimeSpan start = _startTimePicker.Value.TimeOfDay;
            TimeSpan end = _endTimePicker.Value.TimeOfDay;
            if (end <= start)
            {
                MessageBox.Show("Ora e mbarimit duhet te jete pas ores se fillimit.", "Orari", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _staffService.SaveSchedule(new WorkSchedule
                {
                    ScheduleId = _selectedScheduleId,
                    StaffId = Convert.ToInt32(_scheduleStaffComboBox.SelectedValue),
                    WorkDate = _workDatePicker.Value.Date,
                    StartTime = start,
                    EndTime = end,
                    Notes = _scheduleNotesTextBox.Text.Trim()
                });

                LoadData();
                ClearScheduleForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteSchedule()
        {
            if (_selectedScheduleId == 0)
            {
                return;
            }

            try
            {
                _staffService.DeleteSchedule(_selectedScheduleId);
                LoadData();
                ClearScheduleForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FillStaffFromSelection()
        {
            if (_staffGrid.CurrentRow == null || _staffGrid.CurrentRow.DataBoundItem == null)
            {
                return;
            }

            StaffMember staff = (StaffMember)_staffGrid.CurrentRow.DataBoundItem;
            _selectedStaffId = staff.StaffId;
            _fullNameTextBox.Text = staff.FullName;
            _phoneTextBox.Text = staff.Phone;
            _emailTextBox.Text = staff.Email;
            _positionTextBox.Text = staff.Position;
            _activeCheckBox.Checked = staff.IsActive;
            _usernameTextBox.Clear();
            _passwordTextBox.Clear();

            if (_scheduleStaffComboBox.Items.Count > 0)
            {
                _scheduleStaffComboBox.SelectedValue = staff.StaffId;
            }
        }

        private void FillScheduleFromSelection()
        {
            if (_scheduleGrid.CurrentRow == null || _scheduleGrid.CurrentRow.DataBoundItem == null)
            {
                return;
            }

            WorkSchedule schedule = (WorkSchedule)_scheduleGrid.CurrentRow.DataBoundItem;
            _selectedScheduleId = schedule.ScheduleId;
            _scheduleStaffComboBox.SelectedValue = schedule.StaffId;
            _workDatePicker.Value = schedule.WorkDate;
            _startTimePicker.Value = DateTime.Today.Add(schedule.StartTime);
            _endTimePicker.Value = DateTime.Today.Add(schedule.EndTime);
            _scheduleNotesTextBox.Text = schedule.Notes;
        }

        private void ClearStaffForm()
        {
            _selectedStaffId = 0;
            _fullNameTextBox.Clear();
            _phoneTextBox.Clear();
            _emailTextBox.Clear();
            _positionTextBox.Text = "Waiter";
            _usernameTextBox.Clear();
            _passwordTextBox.Clear();
            _activeCheckBox.Checked = true;
            _staffGrid.ClearSelection();
        }

        private void ClearScheduleForm()
        {
            _selectedScheduleId = 0;
            _workDatePicker.Value = DateTime.Today;
            _startTimePicker.Value = DateTime.Today.AddHours(8);
            _endTimePicker.Value = DateTime.Today.AddHours(16);
            _scheduleNotesTextBox.Clear();
            _scheduleGrid.ClearSelection();
        }
    }
}
