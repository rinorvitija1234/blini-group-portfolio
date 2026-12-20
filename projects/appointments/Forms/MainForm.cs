using System;
using System.Drawing;
using System.Windows.Forms;
using HospitalManagementSystem.Forms.Admin;
using HospitalManagementSystem.Forms.Doctor;
using HospitalManagementSystem.Forms.Nurse;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms
{
    public class MainForm : Form
    {
        private readonly UserAccount _currentUser;
        private readonly DashboardService _dashboardService = new DashboardService();
        private FlowLayoutPanel _cardsPanel;

        public MainForm(UserAccount currentUser)
        {
            _currentUser = currentUser;
            BuildLayout();
            LoadDashboard();
        }

        private void BuildLayout()
        {
            Text = "Hospital Management System";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1024, 700);
            UiHelper.ApplyFormTheme(this);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            FlowLayoutPanel menu = new FlowLayoutPanel();
            menu.Dock = DockStyle.Fill;
            menu.FlowDirection = FlowDirection.TopDown;
            menu.WrapContents = false;
            menu.Padding = new Padding(16);
            menu.BackColor = UiHelper.AccentDarkColor;
            root.Controls.Add(menu, 0, 0);

            Label title = UiHelper.CreateHeader("Dashboard");
            title.ForeColor = Color.White;
            menu.Controls.Add(title);
            Label user = UiHelper.CreateLabel(_currentUser.FullName + " - " + _currentUser.Role);
            user.ForeColor = Color.WhiteSmoke;
            menu.Controls.Add(user);

            AddRoleMenus(menu);

            Button logoutButton = UiHelper.CreateDangerButton("Logout");
            logoutButton.Width = 200;
            logoutButton.Click += delegate { Close(); };
            menu.Controls.Add(logoutButton);

            Panel content = new Panel();
            content.Dock = DockStyle.Fill;
            content.Padding = new Padding(24);
            content.BackColor = UiHelper.PageBackColor;
            root.Controls.Add(content, 1, 0);

            Label dashHeader = UiHelper.CreateHeader("Overview");
            dashHeader.ForeColor = UiHelper.AccentColor;
            content.Controls.Add(dashHeader);

            _cardsPanel = new FlowLayoutPanel();
            _cardsPanel.Top = 48;
            _cardsPanel.Left = 0;
            _cardsPanel.Width = 900;
            _cardsPanel.Height = 180;
            _cardsPanel.WrapContents = true;
            content.Controls.Add(_cardsPanel);

            Label note = UiHelper.CreateLabel("Perdorni menune anesore per te menaxhuar pacientet, terminet, dhomat, faturat dhe raportet.");
            note.Top = 240;
            note.Left = 4;
            note.ForeColor = UiHelper.MutedTextColor;
            content.Controls.Add(note);

            Controls.Add(root);
        }

        private void AddRoleMenus(FlowLayoutPanel menu)
        {
            if (_currentUser.IsAdmin || _currentUser.IsReceptionist)
            {
                AddMenuButton(menu, "Patients", delegate { OpenForm(new PatientsForm()); });
                AddMenuButton(menu, "Appointments", delegate { OpenForm(new AppointmentsForm(_currentUser)); });
                AddMenuButton(menu, "Invoices", delegate { OpenForm(new InvoicesForm()); });
            }

            if (_currentUser.IsAdmin)
            {
                AddMenuButton(menu, "Doctors", delegate { OpenForm(new DoctorsForm()); });
                AddMenuButton(menu, "Departments", delegate { OpenForm(new DepartmentsForm()); });
                AddMenuButton(menu, "Rooms", delegate { OpenForm(new RoomsForm(_currentUser)); });
                AddMenuButton(menu, "Users", delegate { OpenForm(new UsersForm()); });
                AddMenuButton(menu, "Reports", delegate { OpenForm(new ReportsForm()); });
            }

            if (_currentUser.IsDoctor)
            {
                AddMenuButton(menu, "My Appointments", delegate { OpenForm(new DoctorWorkspaceForm(_currentUser)); });
            }

            if (_currentUser.IsNurse)
            {
                AddMenuButton(menu, "Room & Notes", delegate { OpenForm(new NurseWorkspaceForm()); });
                AddMenuButton(menu, "Rooms", delegate { OpenForm(new RoomsForm(_currentUser)); });
            }
        }

        private void LoadDashboard()
        {
            DashboardSummary summary = _dashboardService.GetSummary();
            _cardsPanel.Controls.Clear();
            _cardsPanel.Controls.Add(CreateCard("Patients", summary.TotalPatients.ToString()));
            _cardsPanel.Controls.Add(CreateCard("Doctors", summary.TotalDoctors.ToString()));
            _cardsPanel.Controls.Add(CreateCard("Today's Appointments", summary.TodayAppointments.ToString()));
            _cardsPanel.Controls.Add(CreateCard("Available Rooms", summary.AvailableRooms.ToString()));
            _cardsPanel.Controls.Add(CreateCard("Daily Income", MoneyFormatter.Format(summary.DailyIncome)));
        }

        private Control CreateCard(string title, string value)
        {
            Panel panel = new Panel();
            panel.Width = 180;
            panel.Height = 110;
            panel.Margin = new Padding(12);
            panel.BackColor = UiHelper.PanelBackColor;
            panel.BorderStyle = BorderStyle.FixedSingle;

            Label titleLabel = UiHelper.CreateLabel(title);
            titleLabel.Left = 14;
            titleLabel.Top = 16;
            titleLabel.ForeColor = UiHelper.MutedTextColor;
            panel.Controls.Add(titleLabel);

            Label valueLabel = UiHelper.CreateHeader(value);
            valueLabel.Left = 14;
            valueLabel.Top = 42;
            panel.Controls.Add(valueLabel);
            return panel;
        }

        private void AddMenuButton(FlowLayoutPanel menu, string text, MethodInvoker action)
        {
            Button button = UiHelper.CreateButton(text);
            button.Width = 200;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(12, 0, 0, 0);
            button.Click += delegate { action(); LoadDashboard(); };
            menu.Controls.Add(button);
        }

        private void OpenForm(Form form)
        {
            using (form)
            {
                form.ShowDialog(this);
            }
        }
    }
}
