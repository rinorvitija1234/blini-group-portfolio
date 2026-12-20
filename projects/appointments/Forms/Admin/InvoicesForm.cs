using System;
using System.Windows.Forms;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms.Admin
{
    public class InvoicesForm : Form
    {
        private readonly InvoiceService _service = new InvoiceService();
        private readonly PatientService _patientService = new PatientService();
        private readonly BindingSource _binding = new BindingSource();
        private DataGridView _grid;
        private ComboBox _patient;
        private TextBox _serviceName;
        private NumericUpDown _amount;
        private NumericUpDown _paid;
        private Label _change;
        private int _currentId;

        public InvoicesForm()
        {
            Text = "Invoices";
            Width = 1000;
            Height = 600;
            UiHelper.ApplyFormTheme(this);
            BuildLayout();
            LoadInvoices();
        }

        private void BuildLayout()
        {
            SplitContainer split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 580 };
            _grid = new DataGridView { Dock = DockStyle.Fill };
            UiHelper.ConfigureGrid(_grid);
            _grid.SelectionChanged += delegate { BindSelection(); };
            split.Panel1.Controls.Add(_grid);

            FlowLayoutPanel form = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
            form.Controls.Add(UiHelper.CreateHeader("Invoice"));
            form.Controls.Add(UiHelper.CreateLabel("Patient"));
            _patient = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList, DataSource = _patientService.Search(string.Empty), DisplayMember = "FullName", ValueMember = "PatientID" };
            form.Controls.Add(_patient);
            form.Controls.Add(UiHelper.CreateLabel("Service Name"));
            _serviceName = UiHelper.CreateTextBox(); _serviceName.Width = 240; form.Controls.Add(_serviceName);
            form.Controls.Add(UiHelper.CreateLabel("Amount"));
            _amount = new NumericUpDown { Width = 240, DecimalPlaces = 2, Maximum = 100000 };
            _amount.ValueChanged += delegate { UpdateChange(); };
            form.Controls.Add(_amount);
            form.Controls.Add(UiHelper.CreateLabel("Paid Amount"));
            _paid = new NumericUpDown { Width = 240, DecimalPlaces = 2, Maximum = 100000 };
            _paid.ValueChanged += delegate { UpdateChange(); };
            form.Controls.Add(_paid);
            _change = UiHelper.CreateLabel("Change: 0.00 EUR");
            form.Controls.Add(_change);
            Button save = UiHelper.CreateButton("Save"); save.Click += delegate { Save(); }; form.Controls.Add(save);
            Button print = UiHelper.CreateSecondaryButton("Print Invoice"); print.Click += delegate { Print(); }; form.Controls.Add(print);
            split.Panel2.Controls.Add(form);
            Controls.Add(split);
        }

        private void LoadInvoices()
        {
            _binding.DataSource = _service.GetAll();
            _grid.DataSource = _binding;
        }

        private void BindSelection()
        {
            Invoice item = _binding.Current as Invoice;
            if (item == null) return;
            _currentId = item.InvoiceID;
            _patient.SelectedValue = item.PatientID;
            _serviceName.Text = item.ServiceName;
            _amount.Value = item.Amount;
            _paid.Value = item.PaidAmount;
            UpdateChange();
        }

        private void UpdateChange()
        {
            decimal change = _paid.Value > _amount.Value ? _paid.Value - _amount.Value : 0;
            _change.Text = "Change: " + MoneyFormatter.Format(change);
        }

        private void Save()
        {
            _service.Save(new Invoice
            {
                InvoiceID = _currentId,
                PatientID = Convert.ToInt32(_patient.SelectedValue),
                ServiceName = _serviceName.Text.Trim(),
                Amount = _amount.Value,
                PaidAmount = _paid.Value
            });
            LoadInvoices();
        }

        private void Print()
        {
            Invoice item = _binding.Current as Invoice;
            if (item != null)
            {
                ReceiptPrinter.Print(item);
            }
        }
    }
}
