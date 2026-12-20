using System;
using System.ComponentModel;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Admin
{
    public class PatientsForm : Form
    {
        private readonly PatientService _service = new PatientService();
        private readonly BindingSource _binding = new BindingSource();
        private DataGridView _grid;
        private TextBox _searchBox;
        private TextBox _firstName;
        private TextBox _lastName;
        private DateTimePicker _dob;
        private ComboBox _gender;
        private TextBox _phone;
        private TextBox _address;
        private TextBox _bloodType;
        private TextBox _emergency;
        private TextBox _history;
        private TextBox _allergies;
        private int _currentId;

        public PatientsForm()
        {
            BuildLayout();
            LoadPatients();
        }

        private void BuildLayout()
        {
            Text = "Patients";
            Width = 1200;
            Height = 700;
            UiHelper.ApplyFormTheme(this);

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.SplitterDistance = 700;

            Panel left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            split.Panel1.Controls.Add(left);
            left.Controls.Add(UiHelper.CreateHeader("Patients"));
            _searchBox = UiHelper.CreateTextBox();
            _searchBox.Top = 40; _searchBox.Width = 260;
            left.Controls.Add(_searchBox);
            Button search = UiHelper.CreateSecondaryButton("Search");
            search.Left = 270; search.Top = 36; search.Click += delegate { LoadPatients(); };
            left.Controls.Add(search);
            _grid = new DataGridView { Dock = DockStyle.Bottom, Height = 560 };
            UiHelper.ConfigureGrid(_grid);
            _grid.SelectionChanged += delegate { BindSelection(); };
            left.Controls.Add(_grid);

            FlowLayoutPanel form = new FlowLayoutPanel();
            form.Dock = DockStyle.Fill;
            form.FlowDirection = FlowDirection.TopDown;
            form.WrapContents = false;
            form.Padding = new Padding(12);
            split.Panel2.Controls.Add(form);
            form.Controls.Add(UiHelper.CreateHeader("Patient Details"));
            _firstName = AddInput(form, "First Name");
            _lastName = AddInput(form, "Last Name");
            form.Controls.Add(UiHelper.CreateLabel("Date of Birth"));
            _dob = new DateTimePicker { Width = 240 };
            form.Controls.Add(_dob);
            form.Controls.Add(UiHelper.CreateLabel("Gender"));
            _gender = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            _gender.Items.AddRange(new object[] { "Male", "Female", "Other" });
            form.Controls.Add(_gender);
            _phone = AddInput(form, "Phone");
            _address = AddInput(form, "Address");
            _bloodType = AddInput(form, "Blood Type");
            _emergency = AddInput(form, "Emergency Contact");
            _history = AddMultiline(form, "Medical History");
            _allergies = AddMultiline(form, "Allergies");

            Button save = UiHelper.CreateButton("Save");
            save.Click += delegate { Save(); };
            form.Controls.Add(save);
            Button clear = UiHelper.CreateSecondaryButton("Clear");
            clear.Click += delegate { ClearForm(); };
            form.Controls.Add(clear);
            Button delete = UiHelper.CreateDangerButton("Delete");
            delete.Click += delegate { Delete(); };
            form.Controls.Add(delete);

            Controls.Add(split);
        }

        private TextBox AddInput(Control parent, string label)
        {
            parent.Controls.Add(UiHelper.CreateLabel(label));
            TextBox box = UiHelper.CreateTextBox();
            box.Width = 240;
            parent.Controls.Add(box);
            return box;
        }

        private TextBox AddMultiline(Control parent, string label)
        {
            parent.Controls.Add(UiHelper.CreateLabel(label));
            TextBox box = UiHelper.CreateTextBox();
            box.Width = 240;
            box.Height = 56;
            box.Multiline = true;
            parent.Controls.Add(box);
            return box;
        }

        private void LoadPatients()
        {
            _binding.DataSource = _service.Search(_searchBox.Text.Trim());
            _grid.DataSource = _binding;
            UiHelper.HideColumns(_grid, "MedicalHistory", "Address", "EmergencyContact", "Allergies");
        }

        private void BindSelection()
        {
            Patient patient = _binding.Current as Patient;
            if (patient == null) return;
            _currentId = patient.PatientID;
            _firstName.Text = patient.FirstName;
            _lastName.Text = patient.LastName;
            _dob.Value = patient.DateOfBirth;
            _gender.SelectedItem = patient.Gender;
            _phone.Text = patient.PhoneNumber;
            _address.Text = patient.Address;
            _bloodType.Text = patient.BloodType;
            _emergency.Text = patient.EmergencyContact;
            _history.Text = patient.MedicalHistory;
            _allergies.Text = patient.Allergies;
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(_firstName.Text) || string.IsNullOrWhiteSpace(_lastName.Text))
            {
                MessageBox.Show("First name and last name are required.");
                return;
            }

            _service.Save(new Patient
            {
                PatientID = _currentId,
                FirstName = _firstName.Text.Trim(),
                LastName = _lastName.Text.Trim(),
                DateOfBirth = _dob.Value.Date,
                Gender = _gender.Text,
                PhoneNumber = _phone.Text.Trim(),
                Address = _address.Text.Trim(),
                BloodType = _bloodType.Text.Trim(),
                EmergencyContact = _emergency.Text.Trim(),
                MedicalHistory = _history.Text.Trim(),
                Allergies = _allergies.Text.Trim()
            });
            LoadPatients();
            ClearForm();
        }

        private void Delete()
        {
            if (_currentId == 0) return;
            _service.Delete(_currentId);
            LoadPatients();
            ClearForm();
        }

        private void ClearForm()
        {
            _currentId = 0;
            _firstName.Clear(); _lastName.Clear(); _phone.Clear(); _address.Clear(); _bloodType.Clear(); _emergency.Clear(); _history.Clear(); _allergies.Clear();
            _gender.SelectedIndex = -1;
            _dob.Value = DateTime.Today;
        }
    }
}
