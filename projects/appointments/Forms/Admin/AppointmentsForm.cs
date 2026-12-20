using System;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Admin
{
    public class AppointmentsForm : Form
    {
        private readonly AppointmentService _service = new AppointmentService();
        private readonly PatientService _patientService = new PatientService();
        private readonly DoctorService _doctorService = new DoctorService();
        private readonly BindingSource _binding = new BindingSource();
        private readonly UserAccount _currentUser;
        private DataGridView _grid;
        private ComboBox _patient;
        private ComboBox _doctor;
        private DateTimePicker _date;
        private DateTimePicker _time;
        private TextBox _reason;
        private ComboBox _status;
        private int _currentId;

        public AppointmentsForm(UserAccount currentUser)
        {
            _currentUser = currentUser;
            Text = "Appointments";
            Width = 1100;
            Height = 650;
            UiHelper.ApplyFormTheme(this);
            BuildLayout();
            LoadLists();
            LoadAppointments();
        }

        private void BuildLayout()
        {
            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 650 };
            _grid = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(_grid);
            _grid.SelectionChanged += delegate { BindSelection(); };
            split.Panel1.Controls.Add(_grid);

            FlowLayoutPanel form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
            form.Controls.Add(UiHelper.CreateHeader("Appointment Details"));
            form.Controls.Add(UiHelper.CreateLabel("Patient"));
            _patient = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            form.Controls.Add(_patient);
            form.Controls.Add(UiHelper.CreateLabel("Doctor"));
            _doctor = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            form.Controls.Add(_doctor);
            form.Controls.Add(UiHelper.CreateLabel("Date"));
            _date = new DateTimePicker { Width = 250 };
            form.Controls.Add(_date);
            form.Controls.Add(UiHelper.CreateLabel("Time"));
            _time = new DateTimePicker { Width = 250, Format = DateTimePickerFormat.Time, ShowUpDown = true };
            form.Controls.Add(_time);
            form.Controls.Add(UiHelper.CreateLabel("Reason"));
            _reason = UiHelper.CreateTextBox(); _reason.Width = 250; _reason.Multiline = true; _reason.Height = 60;
            form.Controls.Add(_reason);
            form.Controls.Add(UiHelper.CreateLabel("Status"));
            _status = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            _status.Items.AddRange(new object[] { "Pending", "Completed", "Cancelled" });
            form.Controls.Add(_status);

            Button save = UiHelper.CreateButton("Save"); save.Click += delegate { Save(); }; form.Controls.Add(save);
            Button checkIn = UiHelper.CreateSecondaryButton("Check-In"); checkIn.Click += delegate { CheckIn(); }; form.Controls.Add(checkIn);
            if (_currentUser.IsAdmin)
            {
                Button delete = UiHelper.CreateDangerButton("Delete"); delete.Click += delegate { Delete(); }; form.Controls.Add(delete);
            }

            split.Panel2.Controls.Add(form);
            Controls.Add(split);
        }

        private void LoadLists()
        {
            _patient.DataSource = _patientService.Search(string.Empty);
            _patient.DisplayMember = "FullName";
            _patient.ValueMember = "PatientID";
            _doctor.DataSource = _doctorService.Search(string.Empty);
            _doctor.DisplayMember = "FullName";
            _doctor.ValueMember = "DoctorID";
        }

        private void LoadAppointments()
        {
            _binding.DataSource = _service.GetAll(null, null);
            _grid.DataSource = _binding;
        }

        private void BindSelection()
        {
            Appointment item = _binding.Current as Appointment;
            if (item == null) return;
            _currentId = item.AppointmentID;
            _patient.SelectedValue = item.PatientID;
            _doctor.SelectedValue = item.DoctorID;
            _date.Value = item.AppointmentDate;
            _time.Value = DateTime.Today.Add(item.AppointmentTime);
            _reason.Text = item.Reason;
            _status.SelectedItem = item.Status;
        }

        private void Save()
        {
            try
            {
                _service.Save(new Appointment
                {
                    AppointmentID = _currentId,
                    PatientID = Convert.ToInt32(_patient.SelectedValue),
                    DoctorID = Convert.ToInt32(_doctor.SelectedValue),
                    AppointmentDate = _date.Value.Date,
                    AppointmentTime = _time.Value.TimeOfDay,
                    Reason = _reason.Text.Trim(),
                    Status = _status.Text
                });
                LoadAppointments();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Appointment", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void CheckIn()
        {
            if (_currentId == 0) return;
            _service.CheckIn(_currentId);
            LoadAppointments();
        }

        private void Delete()
        {
            if (_currentId == 0) return;
            _service.Delete(_currentId);
            LoadAppointments();
        }
    }
}
