using System;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Doctor
{
    public class DoctorWorkspaceForm : Form
    {
        private readonly AppointmentService _service = new AppointmentService();
        private readonly BindingSource _binding = new BindingSource();
        private readonly UserAccount _currentUser;
        private DataGridView _grid;
        private TextBox _diagnosis;
        private TextBox _therapy;
        private TextBox _recommendation;
        private TextBox _prescription;
        private ComboBox _status;

        public DoctorWorkspaceForm(UserAccount currentUser)
        {
            _currentUser = currentUser;
            Text = "Doctor Workspace";
            Width = 1100;
            Height = 650;
            UiHelper.ApplyFormTheme(this);
            BuildLayout();
            LoadAppointments();
        }

        private void BuildLayout()
        {
            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 640 };
            _grid = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(_grid);
            split.Panel1.Controls.Add(_grid);

            FlowLayoutPanel panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
            panel.Controls.Add(UiHelper.CreateHeader("Clinical Notes"));
            panel.Controls.Add(UiHelper.CreateLabel("Diagnosis"));
            _diagnosis = MakeArea(); panel.Controls.Add(_diagnosis);
            panel.Controls.Add(UiHelper.CreateLabel("Therapy"));
            _therapy = MakeArea(); panel.Controls.Add(_therapy);
            panel.Controls.Add(UiHelper.CreateLabel("Recommendation"));
            _recommendation = MakeArea(); panel.Controls.Add(_recommendation);
            panel.Controls.Add(UiHelper.CreateLabel("Prescription"));
            _prescription = MakeArea(); panel.Controls.Add(_prescription);
            panel.Controls.Add(UiHelper.CreateLabel("Visit Status"));
            _status = new ComboBox { Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            _status.Items.AddRange(new object[] { "Pending", "Completed", "Cancelled" });
            panel.Controls.Add(_status);
            Button save = UiHelper.CreateButton("Save Notes");
            save.Click += delegate { Save(); };
            panel.Controls.Add(save);
            split.Panel2.Controls.Add(panel);
            Controls.Add(split);
        }

        private TextBox MakeArea()
        {
            TextBox box = UiHelper.CreateTextBox();
            box.Width = 250;
            box.Height = 54;
            box.Multiline = true;
            return box;
        }

        private void LoadAppointments()
        {
            _binding.DataSource = _service.GetAll(DateTime.Today, _currentUser.DoctorID);
            _grid.DataSource = _binding;
            _grid.SelectionChanged += delegate
            {
                Appointment item = _binding.Current as Appointment;
                if (item == null) return;
                _diagnosis.Text = item.Diagnosis;
                _therapy.Text = item.Therapy;
                _recommendation.Text = item.Recommendation;
                _prescription.Text = item.Prescription;
                _status.SelectedItem = item.Status;
            };
        }

        private void Save()
        {
            Appointment item = _binding.Current as Appointment;
            if (item == null) return;
            item.Diagnosis = _diagnosis.Text.Trim();
            item.Therapy = _therapy.Text.Trim();
            item.Recommendation = _recommendation.Text.Trim();
            item.Prescription = _prescription.Text.Trim();
            item.Status = _status.Text;
            _service.UpdateClinicalNotes(item);
            LoadAppointments();
        }
    }
}
