using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms.Waiter
{
    public class PaymentForm : Form
    {
        private readonly OrderService _orderService = new OrderService();
        private readonly Order _order;
        private readonly IList<OrderItem> _items;
        private readonly decimal _total;
        private NumericUpDown _amountPaidNumeric;
        private Label _changeLabel;
        private ComboBox _methodComboBox;
        private CheckBox _printCheckBox;

        public PaymentForm(Order order, IList<OrderItem> items)
        {
            _order = order;
            _items = items;
            _total = CalculateTotal(items);
            BuildLayout();
            UpdateChange();
        }

        private void BuildLayout()
        {
            Text = "Pagesa";
            StartPosition = FormStartPosition.CenterParent;
            UiHelper.ApplyFormTheme(this);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(360, 300);

            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.Padding = new Padding(18);
            panel.RowCount = 10;
            panel.ColumnCount = 1;
            Controls.Add(panel);

            Label title = UiHelper.CreateHeader("Pagesa e fatures");
            title.ForeColor = UiHelper.AccentColor;
            panel.Controls.Add(title, 0, 0);

            panel.Controls.Add(UiHelper.CreateLabel("Totali: " + MoneyFormatter.Format(_total)), 0, 1);
            panel.Controls.Add(UiHelper.CreateLabel("Shuma qe jep klienti"), 0, 2);

            _amountPaidNumeric = new NumericUpDown();
            _amountPaidNumeric.DecimalPlaces = 2;
            _amountPaidNumeric.Maximum = 1000000;
            _amountPaidNumeric.Minimum = 0;
            _amountPaidNumeric.Increment = 0.50M;
            _amountPaidNumeric.Value = _total;
            _amountPaidNumeric.Dock = DockStyle.Top;
            _amountPaidNumeric.ValueChanged += delegate { UpdateChange(); };
            panel.Controls.Add(_amountPaidNumeric, 0, 3);

            _changeLabel = UiHelper.CreateLabel(string.Empty);
            _changeLabel.Font = new Font(UiHelper.DefaultFont.FontFamily, 11F, FontStyle.Bold);
            panel.Controls.Add(_changeLabel, 0, 4);

            panel.Controls.Add(UiHelper.CreateLabel("Metoda"), 0, 5);
            _methodComboBox = new ComboBox();
            _methodComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _methodComboBox.Items.AddRange(new object[] { "Cash", "Card" });
            _methodComboBox.SelectedIndex = 0;
            _methodComboBox.Dock = DockStyle.Top;
            panel.Controls.Add(_methodComboBox, 0, 6);

            _printCheckBox = new CheckBox();
            _printCheckBox.Text = "Printo faturen pas pageses";
            _printCheckBox.Checked = true;
            panel.Controls.Add(_printCheckBox, 0, 7);

            Button payButton = UiHelper.CreateButton("Paguaj");
            payButton.Dock = DockStyle.Top;
            payButton.Click += delegate { Pay(); };
            panel.Controls.Add(payButton, 0, 8);

            AcceptButton = payButton;
        }

        private void UpdateChange()
        {
            decimal change = _amountPaidNumeric.Value - _total;
            if (change < 0)
            {
                _changeLabel.ForeColor = Color.DarkRed;
                _changeLabel.Text = "Mungon: " + MoneyFormatter.Format(Math.Abs(change));
            }
            else
            {
                _changeLabel.ForeColor = UiHelper.AccentColor;
                _changeLabel.Text = "Kusuri: " + MoneyFormatter.Format(change);
            }
        }

        private void Pay()
        {
            try
            {
                Payment payment = _orderService.PayOrder(_order.OrderId, _amountPaidNumeric.Value, Convert.ToString(_methodComboBox.SelectedItem));
                Order paidOrder = _orderService.GetOrderById(_order.OrderId);

                if (_printCheckBox.Checked)
                {
                    ReceiptPrinter.Print(paidOrder, _items, payment);
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static decimal CalculateTotal(IList<OrderItem> items)
        {
            decimal total = 0;
            for (int i = 0; i < items.Count; i++)
            {
                total += items[i].LineTotal;
            }

            return total;
        }
    }
}
