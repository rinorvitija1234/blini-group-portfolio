using System;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Admin
{
    public class ReportsForm : Form
    {
        private readonly ReportService _service = new ReportService();
        private DataGridView _appointmentsGrid;
        private DataGridView _paymentsGrid;
        private DateTimePicker _from;
        private DateTimePicker _to;

        public ReportsForm()
        {
            Text = "Reports";
            Width = 1100;
            Height = 650;
            UiHelper.ApplyFormTheme(this);

            Panel top = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(10) };
            Label fromLabel = UiHelper.CreateLabel("From");
            fromLabel.Left = 10;
            fromLabel.Top = 14;
            top.Controls.Add(fromLabel);
            _from = new DateTimePicker { Left = 50, Width = 180, Value = DateTime.Today.AddDays(-7) };
            top.Controls.Add(_from);
            Label toLabel = UiHelper.CreateLabel("To");
            toLabel.Left = 250;
            toLabel.Top = 14;
            top.Controls.Add(toLabel);
            _to = new DateTimePicker { Left = 280, Width = 180, Value = DateTime.Today };
            top.Controls.Add(_to);
            Button load = UiHelper.CreateButton("Load Reports");
            load.Left = 480; load.Top = 8; load.Click += delegate { LoadReports(); };
            top.Controls.Add(load);
            Controls.Add(top);

            TabControl tabs = new TabControl { Dock = DockStyle.Fill };
            TabPage appointmentsTab = new TabPage("Appointments");
            _appointmentsGrid = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(_appointmentsGrid);
            appointmentsTab.Controls.Add(_appointmentsGrid);
            tabs.TabPages.Add(appointmentsTab);
            TabPage paymentsTab = new TabPage("Payments");
            _paymentsGrid = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(_paymentsGrid);
            paymentsTab.Controls.Add(_paymentsGrid);
            tabs.TabPages.Add(paymentsTab);
            Controls.Add(tabs);
            LoadReports();
        }

        private void LoadReports()
        {
            _appointmentsGrid.DataSource = _service.GetAppointmentsReport(_from.Value.Date, _to.Value.Date);
            _paymentsGrid.DataSource = _service.GetPaymentsReport(_from.Value.Date, _to.Value.Date);
        }
    }
}
