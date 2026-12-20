using System;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Admin
{
    public class DepartmentsForm : Form
    {
        private readonly DepartmentService _service = new DepartmentService();
        private readonly BindingSource _binding = new BindingSource();
        private DataGridView _grid;
        private TextBox _name;
        private TextBox _description;
        private int _currentId;

        public DepartmentsForm()
        {
            Text = "Departments";
            Width = 800;
            Height = 500;
            UiHelper.ApplyFormTheme(this);

            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 430 };
            _grid = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(_grid);
            _grid.SelectionChanged += delegate { BindSelection(); };
            split.Panel1.Controls.Add(_grid);

            FlowLayoutPanel form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
            form.Controls.Add(UiHelper.CreateHeader("Department"));
            form.Controls.Add(UiHelper.CreateLabel("Name"));
            _name = UiHelper.CreateTextBox(); _name.Width = 220; form.Controls.Add(_name);
            form.Controls.Add(UiHelper.CreateLabel("Description"));
            _description = UiHelper.CreateTextBox(); _description.Multiline = true; _description.Width = 220; _description.Height = 70; form.Controls.Add(_description);
            Button save = UiHelper.CreateButton("Save"); save.Click += delegate { Save(); }; form.Controls.Add(save);
            Button clear = UiHelper.CreateSecondaryButton("Clear"); clear.Click += delegate { ClearForm(); }; form.Controls.Add(clear);
            Button delete = UiHelper.CreateDangerButton("Delete"); delete.Click += delegate { Delete(); }; form.Controls.Add(delete);
            split.Panel2.Controls.Add(form);
            Controls.Add(split);
            LoadDepartments();
        }

        private void LoadDepartments()
        {
            _binding.DataSource = _service.GetAll();
            _grid.DataSource = _binding;
        }

        private void BindSelection()
        {
            Department department = _binding.Current as Department;
            if (department == null) return;
            _currentId = department.DepartmentID;
            _name.Text = department.DepartmentName;
            _description.Text = department.Description;
        }

        private void Save()
        {
            _service.Save(new Department { DepartmentID = _currentId, DepartmentName = _name.Text.Trim(), Description = _description.Text.Trim() });
            LoadDepartments();
            ClearForm();
        }

        private void Delete()
        {
            if (_currentId == 0) return;
            _service.Delete(_currentId);
            LoadDepartments();
            ClearForm();
        }

        private void ClearForm()
        {
            _currentId = 0; _name.Clear(); _description.Clear();
        }
    }
}
