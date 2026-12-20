using System;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Admin
{
    public class RoomsForm : Form
    {
        private readonly RoomService _service = new RoomService();
        private readonly PatientService _patientService = new PatientService();
        private readonly BindingSource _binding = new BindingSource();
        private readonly UserAccount _currentUser;
        private DataGridView _grid;
        private TextBox _roomNumber;
        private TextBox _roomType;
        private ComboBox _status;
        private ComboBox _patient;
        private TextBox _notes;
        private int _currentId;

        public RoomsForm(UserAccount currentUser)
        {
            _currentUser = currentUser;
            Text = "Rooms";
            Width = 1000;
            Height = 600;
            UiHelper.ApplyFormTheme(this);
            BuildLayout();
            LoadRooms();
        }

        private void BuildLayout()
        {
            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 580 };
            _grid = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(_grid);
            _grid.SelectionChanged += delegate { BindSelection(); };
            split.Panel1.Controls.Add(_grid);

            FlowLayoutPanel form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
            form.Controls.Add(UiHelper.CreateHeader("Room Details"));
            form.Controls.Add(UiHelper.CreateLabel("Room Number"));
            _roomNumber = UiHelper.CreateTextBox(); _roomNumber.Width = 220; form.Controls.Add(_roomNumber);
            form.Controls.Add(UiHelper.CreateLabel("Room Type"));
            _roomType = UiHelper.CreateTextBox(); _roomType.Width = 220; form.Controls.Add(_roomType);
            form.Controls.Add(UiHelper.CreateLabel("Status"));
            _status = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            _status.Items.AddRange(new object[] { "Available", "Occupied", "Cleaning", "Maintenance" });
            form.Controls.Add(_status);
            form.Controls.Add(UiHelper.CreateLabel("Patient"));
            _patient = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = _patientService.Search(string.Empty), DisplayMember = "FullName", ValueMember = "PatientID" };
            form.Controls.Add(_patient);
            form.Controls.Add(UiHelper.CreateLabel("Nurse Notes"));
            _notes = UiHelper.CreateTextBox(); _notes.Width = 220; _notes.Height = 60; _notes.Multiline = true; form.Controls.Add(_notes);
            Button save = UiHelper.CreateButton("Save"); save.Click += delegate { Save(); }; form.Controls.Add(save);
            if (_currentUser.IsAdmin)
            {
                Button clear = UiHelper.CreateSecondaryButton("Clear"); clear.Click += delegate { ClearForm(); }; form.Controls.Add(clear);
            }
            split.Panel2.Controls.Add(form);
            Controls.Add(split);
        }

        private void LoadRooms()
        {
            _binding.DataSource = _service.GetAll();
            _grid.DataSource = _binding;
        }

        private void BindSelection()
        {
            Room room = _binding.Current as Room;
            if (room == null) return;
            _currentId = room.RoomID;
            _roomNumber.Text = room.RoomNumber;
            _roomType.Text = room.RoomType;
            _status.SelectedItem = room.Status;
            if (room.PatientID.HasValue) _patient.SelectedValue = room.PatientID.Value;
            _notes.Text = room.NurseNotes;
            if (_currentUser.IsNurse)
            {
                _roomNumber.Enabled = false;
                _roomType.Enabled = false;
                _patient.Enabled = false;
            }
        }

        private void Save()
        {
            _service.Save(new Room
            {
                RoomID = _currentId,
                RoomNumber = _roomNumber.Text.Trim(),
                RoomType = _roomType.Text.Trim(),
                Status = _status.Text,
                PatientID = _status.Text == "Occupied" ? (int?)Convert.ToInt32(_patient.SelectedValue) : null,
                NurseNotes = _notes.Text.Trim()
            });
            LoadRooms();
        }

        private void ClearForm()
        {
            _currentId = 0; _roomNumber.Clear(); _roomType.Clear(); _notes.Clear(); _status.SelectedIndex = -1;
        }
    }
}
