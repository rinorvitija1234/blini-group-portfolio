using System;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Admin
{
    public class DoctorsForm : Form
    {
        private readonly DoctorService _service = new DoctorService();
        private readonly DepartmentService _departmentService = new DepartmentService();
        private readonly BindingSource _binding = new BindingSource();
        private DataGridView _grid;
        private TextBox _search;
        private TextBox _firstName;
        private TextBox _lastName;
        private TextBox _specialization;
        private TextBox _phone;
        private TextBox _email;
        private TextBox _schedule;
        private ComboBox _department;
        private ComboBox _status;
        private int _currentId;

        public DoctorsForm()
        {
            Text = "Doctors";
            Width = 1100;
            Height = 650;
            UiHelper.ApplyFormTheme(this);

            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 650 };
            Panel left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            split.Panel1.Controls.Add(left);
            left.Controls.Add(UiHelper.CreateHeader("Doctors"));
            _search = UiHelper.CreateTextBox(); _search.Top = 40; _search.Width = 220; left.Controls.Add(_search);
            Button searchButton = UiHelper.CreateSecondaryButton("Search"); searchButton.Left = 230; searchButton.Top = 36; searchButton.Click += delegate { LoadDoctors(); }; left.Controls.Add(searchButton);
            _grid = new DataGridView { Dock = DockStyle.Bottom, Height = 520 };
            UiHelper.ConfigureGrid(_grid);
            _grid.SelectionChanged += delegate { BindSelection(); };
            left.Controls.Add(_grid);

            FlowLayoutPanel form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
            split.Panel2.Controls.Add(form);
            form.Controls.Add(UiHelper.CreateHeader("Doctor Details"));
            _firstName = AddInput(form, "First Name");
            _lastName = AddInput(form, "Last Name");
            _specialization = AddInput(form, "Specialization");
            _phone = AddInput(form, "Phone");
            _email = AddInput(form, "Email");
            form.Controls.Add(UiHelper.CreateLabel("Department"));
            _department = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = _departmentService.GetAll(), DisplayMember = "DepartmentName", ValueMember = "DepartmentID" };
            form.Controls.Add(_department);
            _schedule = AddInput(form, "Working Schedule");
            form.Controls.Add(UiHelper.CreateLabel("Status"));
            _status = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            _status.Items.AddRange(new object[] { "Active", "Inactive" });
            form.Controls.Add(_status);
            Button save = UiHelper.CreateButton("Save"); save.Click += delegate { Save(); }; form.Controls.Add(save);
            Button clear = UiHelper.CreateSecondaryButton("Clear"); clear.Click += delegate { ClearForm(); }; form.Controls.Add(clear);
            Button delete = UiHelper.CreateDangerButton("Delete"); delete.Click += delegate { Delete(); }; form.Controls.Add(delete);
            Controls.Add(split);
            LoadDoctors();
        }

        private TextBox AddInput(Control parent, string label)
        {
            parent.Controls.Add(UiHelper.CreateLabel(label));
            TextBox box = UiHelper.CreateTextBox();
            box.Width = 240;
            parent.Controls.Add(box);
            return box;
        }

        private void LoadDoctors()
        {
            _binding.DataSource = _service.Search(_search.Text.Trim());
            _grid.DataSource = _binding;
        }

        private void BindSelection()
        {
            HospitalManagementSystem.Models.Doctor doctor = _binding.Current as HospitalManagementSystem.Models.Doctor;
            if (doctor == null) return;
            _currentId = doctor.DoctorID;
            _firstName.Text = doctor.FirstName;
            _lastName.Text = doctor.LastName;
            _specialization.Text = doctor.Specialization;
            _phone.Text = doctor.PhoneNumber;
            _email.Text = doctor.Email;
            _department.SelectedValue = doctor.DepartmentID;
            _schedule.Text = doctor.WorkingSchedule;
            _status.SelectedItem = doctor.Status;
        }

        private void Save()
        {
            _service.Save(new HospitalManagementSystem.Models.Doctor
            {
                DoctorID = _currentId,
                FirstName = _firstName.Text.Trim(),
                LastName = _lastName.Text.Trim(),
                Specialization = _specialization.Text.Trim(),
                PhoneNumber = _phone.Text.Trim(),
                Email = _email.Text.Trim(),
                DepartmentID = Convert.ToInt32(_department.SelectedValue),
                WorkingSchedule = _schedule.Text.Trim(),
                Status = _status.Text
            });
            LoadDoctors();
            ClearForm();
        }

        private void Delete()
        {
            if (_currentId == 0) return;
            _service.Delete(_currentId);
            LoadDoctors();
            ClearForm();
        }

        private void ClearForm()
        {
            _currentId = 0;
            _firstName.Clear(); _lastName.Clear(); _specialization.Clear(); _phone.Clear(); _email.Clear(); _schedule.Clear();
            _status.SelectedIndex = -1;
        }
    }
}
