using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms.Waiter
{
    public class OrdersForm : Form
    {
        private readonly UserAccount _currentUser;
        private readonly TableService _tableService = new TableService();
        private readonly ProductService _productService = new ProductService();
        private readonly OrderService _orderService = new OrderService();
        private DataGridView _tablesGrid;
        private DataGridView _ordersGrid;
        private DataGridView _itemsGrid;
        private ComboBox _productComboBox;
        private ComboBox _transferTableComboBox;
        private NumericUpDown _quantityNumeric;
        private NumericUpDown _itemQuantityNumeric;
        private Label _currentOrderLabel;
        private Label _totalLabel;
        private Order _currentOrder;
        private IList<OrderItem> _currentItems = new List<OrderItem>();

        public OrdersForm(UserAccount currentUser)
        {
            _currentUser = currentUser;
            BuildLayout();
            LoadInitialData();
        }

        private void BuildLayout()
        {
            Text = "Porosite";
            StartPosition = FormStartPosition.CenterParent;
            UiHelper.ApplyFormTheme(this);
            Size = new Size(1150, 680);
            MinimumSize = new Size(1000, 610);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 2;
            root.RowCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            Controls.Add(root);

            root.Controls.Add(CreateTablesPanel(), 0, 0);
            root.Controls.Add(CreateOrderPanel(), 1, 0);
        }

        private Control CreateTablesPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.RowCount = 7;
            panel.ColumnCount = 1;
            panel.Padding = new Padding(0, 0, 10, 0);

            Label title = UiHelper.CreateHeader("Tavolinat");
            title.ForeColor = UiHelper.AccentColor;
            panel.Controls.Add(title, 0, 0);

            _tablesGrid = new DataGridView();
            _tablesGrid.Height = 250;
            _tablesGrid.Dock = DockStyle.Top;
            UiHelper.ConfigureGrid(_tablesGrid);
            _tablesGrid.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs e) { ColorTableRow(_tablesGrid, e.RowIndex); };
            _tablesGrid.DoubleClick += delegate { CreateOrLoadOrderForSelectedTable(); };
            panel.Controls.Add(_tablesGrid, 0, 1);

            FlowLayoutPanel tableButtons = new FlowLayoutPanel();
            tableButtons.Dock = DockStyle.Top;
            tableButtons.AutoSize = true;
            panel.Controls.Add(tableButtons, 0, 2);

            Button loadButton = UiHelper.CreateButton("Hap/Ngarko porosi");
            loadButton.Click += delegate { CreateOrLoadOrderForSelectedTable(); };
            tableButtons.Controls.Add(loadButton);

            Button refreshButton = UiHelper.CreateSecondaryButton("Rifresko");
            refreshButton.Click += delegate { LoadTablesAndOpenOrders(); };
            tableButtons.Controls.Add(refreshButton);

            panel.Controls.Add(UiHelper.CreateHeader("Porosite aktive"), 0, 3);

            _ordersGrid = new DataGridView();
            _ordersGrid.Dock = DockStyle.Fill;
            UiHelper.ConfigureGrid(_ordersGrid);
            _ordersGrid.DoubleClick += delegate { LoadSelectedOpenOrder(); };
            panel.Controls.Add(_ordersGrid, 0, 4);

            Button loadOrderButton = UiHelper.CreateButton("Ngarko porosine");
            loadOrderButton.Dock = DockStyle.Top;
            loadOrderButton.Click += delegate { LoadSelectedOpenOrder(); };
            panel.Controls.Add(loadOrderButton, 0, 5);

            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return panel;
        }

        private Control CreateOrderPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.RowCount = 11;
            panel.ColumnCount = 1;

            _currentOrderLabel = UiHelper.CreateHeader("Nuk ka porosi te zgjedhur");
            _currentOrderLabel.ForeColor = UiHelper.AccentColor;
            panel.Controls.Add(_currentOrderLabel, 0, 0);

            FlowLayoutPanel addPanel = new FlowLayoutPanel();
            addPanel.Dock = DockStyle.Top;
            addPanel.AutoSize = true;
            addPanel.Controls.Add(UiHelper.CreateLabel("Artikulli:"));
            _productComboBox = new ComboBox();
            _productComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _productComboBox.Width = 240;
            addPanel.Controls.Add(_productComboBox);
            addPanel.Controls.Add(UiHelper.CreateLabel("Sasia:"));
            _quantityNumeric = new NumericUpDown();
            _quantityNumeric.Minimum = 1;
            _quantityNumeric.Maximum = 100;
            _quantityNumeric.Value = 1;
            _quantityNumeric.Width = 60;
            addPanel.Controls.Add(_quantityNumeric);
            Button addItemButton = UiHelper.CreateButton("Shto");
            addItemButton.Click += delegate { AddItem(); };
            addPanel.Controls.Add(addItemButton);
            panel.Controls.Add(addPanel, 0, 1);

            _itemsGrid = new DataGridView();
            _itemsGrid.Dock = DockStyle.Fill;
            UiHelper.ConfigureGrid(_itemsGrid);
            _itemsGrid.SelectionChanged += delegate { FillItemQuantity(); };
            panel.Controls.Add(_itemsGrid, 0, 2);

            FlowLayoutPanel itemButtons = new FlowLayoutPanel();
            itemButtons.Dock = DockStyle.Top;
            itemButtons.AutoSize = true;
            itemButtons.Controls.Add(UiHelper.CreateLabel("Sasia e artikullit:"));
            _itemQuantityNumeric = new NumericUpDown();
            _itemQuantityNumeric.Minimum = 0;
            _itemQuantityNumeric.Maximum = 100;
            _itemQuantityNumeric.Width = 60;
            itemButtons.Controls.Add(_itemQuantityNumeric);

            Button updateQtyButton = UiHelper.CreateButton("Ndrysho sasi");
            updateQtyButton.Click += delegate { UpdateItemQuantity(); };
            itemButtons.Controls.Add(updateQtyButton);

            Button removeButton = UiHelper.CreateDangerButton("Largo artikull");
            removeButton.Click += delegate { RemoveItem(); };
            itemButtons.Controls.Add(removeButton);
            panel.Controls.Add(itemButtons, 0, 3);

            _totalLabel = UiHelper.CreateHeader("Totali: 0.00 EUR");
            panel.Controls.Add(_totalLabel, 0, 4);

            FlowLayoutPanel transferPanel = new FlowLayoutPanel();
            transferPanel.Dock = DockStyle.Top;
            transferPanel.AutoSize = true;
            transferPanel.Controls.Add(UiHelper.CreateLabel("Transfero ne:"));
            _transferTableComboBox = new ComboBox();
            _transferTableComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _transferTableComboBox.Width = 150;
            transferPanel.Controls.Add(_transferTableComboBox);
            Button transferButton = UiHelper.CreateButton("Transfero");
            transferButton.Click += delegate { TransferOrder(); };
            transferPanel.Controls.Add(transferButton);
            panel.Controls.Add(transferPanel, 0, 5);

            FlowLayoutPanel bottomButtons = new FlowLayoutPanel();
            bottomButtons.Dock = DockStyle.Top;
            bottomButtons.AutoSize = true;
            Button printButton = UiHelper.CreateSecondaryButton("Printo faturen");
            printButton.Click += delegate { PrintCurrentReceipt(); };
            bottomButtons.Controls.Add(printButton);
            Button paymentButton = UiHelper.CreateButton("Pagesa");
            paymentButton.Click += delegate { PayCurrentOrder(); };
            bottomButtons.Controls.Add(paymentButton);
            panel.Controls.Add(bottomButtons, 0, 6);

            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return panel;
        }

        private void LoadInitialData()
        {
            _productComboBox.DataSource = _productService.GetProducts(true);
            _productComboBox.DisplayMember = "Name";
            _productComboBox.ValueMember = "ProductId";
            LoadTablesAndOpenOrders();
            LoadCurrentOrder();
        }

        private void LoadTablesAndOpenOrders()
        {
            _tablesGrid.DataSource = _tableService.GetTables(true);
            UiHelper.HideColumns(_tablesGrid, "TableId", "Notes", "IsActive");

            _ordersGrid.DataSource = _orderService.GetOpenOrders();
            UiHelper.HideColumns(_ordersGrid, "OrderId", "TableId", "StaffId", "ClosedAt");
        }

        private void CreateOrLoadOrderForSelectedTable()
        {
            if (_tablesGrid.CurrentRow == null || _tablesGrid.CurrentRow.DataBoundItem == null)
            {
                MessageBox.Show("Zgjidh tavolinen.", "Porosite", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!_currentUser.StaffId.HasValue)
            {
                MessageBox.Show("Perdoruesi nuk eshte i lidhur me staf.", "Porosite", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                RestaurantTable table = (RestaurantTable)_tablesGrid.CurrentRow.DataBoundItem;
                Order order = _orderService.GetOpenOrderForTable(table.TableId);
                if (order == null)
                {
                    order = _orderService.CreateOrder(table.TableId, _currentUser.StaffId.Value);
                }

                _currentOrder = order;
                LoadTablesAndOpenOrders();
                LoadCurrentOrder();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSelectedOpenOrder()
        {
            if (_ordersGrid.CurrentRow == null || _ordersGrid.CurrentRow.DataBoundItem == null)
            {
                return;
            }

            Order order = (Order)_ordersGrid.CurrentRow.DataBoundItem;
            _currentOrder = _orderService.GetOrderById(order.OrderId);
            LoadCurrentOrder();
        }

        private void LoadCurrentOrder()
        {
            if (_currentOrder == null)
            {
                _currentItems = new List<OrderItem>();
                _itemsGrid.DataSource = _currentItems;
                _currentOrderLabel.Text = "Nuk ka porosi te zgjedhur";
                _totalLabel.Text = "Totali: 0.00 EUR";
                LoadTransferTables();
                return;
            }

            _currentOrder = _orderService.GetOrderById(_currentOrder.OrderId);
            _currentItems = _orderService.GetOrderItems(_currentOrder.OrderId);
            _itemsGrid.DataSource = _currentItems;
            UiHelper.HideColumns(_itemsGrid, "OrderItemId", "OrderId", "ProductId");

            _currentOrderLabel.Text = "Porosia #" + _currentOrder.OrderId + " - Tavolina " + _currentOrder.TableNumber;
            _totalLabel.Text = "Totali: " + MoneyFormatter.Format(CalculateTotal(_currentItems));
            LoadTransferTables();
        }

        private void LoadTransferTables()
        {
            if (_transferTableComboBox == null)
            {
                return;
            }

            IList<RestaurantTable> allTables = _tableService.GetTables(true);
            List<RestaurantTable> targets = new List<RestaurantTable>();
            for (int i = 0; i < allTables.Count; i++)
            {
                RestaurantTable table = allTables[i];
                bool isCurrent = _currentOrder != null && table.TableId == _currentOrder.TableId;
                if (!isCurrent && table.Status != TableStatus.Occupied)
                {
                    targets.Add(table);
                }
            }

            _transferTableComboBox.DataSource = targets;
            _transferTableComboBox.DisplayMember = "TableNumber";
            _transferTableComboBox.ValueMember = "TableId";
        }

        private void AddItem()
        {
            if (_currentOrder == null && !CreateOrderFromSelectedTable())
            {
                return;
            }

            if (_productComboBox.SelectedValue == null)
            {
                MessageBox.Show("Zgjidh artikullin.", "Porosite", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _orderService.AddItem(_currentOrder.OrderId, Convert.ToInt32(_productComboBox.SelectedValue), (int)_quantityNumeric.Value);
                LoadCurrentOrder();
                LoadTablesAndOpenOrders();
                MessageBox.Show("Artikulli u shtua ne porosi.", "Porosite", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateItemQuantity()
        {
            if (_itemsGrid.CurrentRow == null || _itemsGrid.CurrentRow.DataBoundItem == null)
            {
                return;
            }

            try
            {
                OrderItem item = (OrderItem)_itemsGrid.CurrentRow.DataBoundItem;
                _orderService.UpdateItemQuantity(item.OrderItemId, (int)_itemQuantityNumeric.Value);
                LoadCurrentOrder();
                LoadTablesAndOpenOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RemoveItem()
        {
            if (_itemsGrid.CurrentRow == null || _itemsGrid.CurrentRow.DataBoundItem == null)
            {
                return;
            }

            try
            {
                OrderItem item = (OrderItem)_itemsGrid.CurrentRow.DataBoundItem;
                _orderService.RemoveItem(item.OrderItemId);
                LoadCurrentOrder();
                LoadTablesAndOpenOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TransferOrder()
        {
            if (!EnsureCurrentOrder())
            {
                return;
            }

            if (_transferTableComboBox.SelectedValue == null)
            {
                MessageBox.Show("Nuk ka tavoline te lire per transfer.", "Transfer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _orderService.TransferOrder(_currentOrder.OrderId, Convert.ToInt32(_transferTableComboBox.SelectedValue));
                _currentOrder = _orderService.GetOrderById(_currentOrder.OrderId);
                LoadTablesAndOpenOrders();
                LoadCurrentOrder();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PayCurrentOrder()
        {
            if (!EnsureCurrentOrder())
            {
                return;
            }

            if (_currentItems.Count == 0)
            {
                MessageBox.Show("Porosia nuk ka artikuj.", "Pagesa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (PaymentForm form = new PaymentForm(_currentOrder, _currentItems))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    _currentOrder = null;
                    LoadTablesAndOpenOrders();
                    LoadCurrentOrder();
                }
            }
        }

        private void PrintCurrentReceipt()
        {
            if (!EnsureCurrentOrder())
            {
                return;
            }

            try
            {
                ReceiptPrinter.Print(_currentOrder, _currentItems, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Printim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FillItemQuantity()
        {
            if (_itemsGrid.CurrentRow == null || _itemsGrid.CurrentRow.DataBoundItem == null)
            {
                _itemQuantityNumeric.Value = 0;
                return;
            }

            OrderItem item = (OrderItem)_itemsGrid.CurrentRow.DataBoundItem;
            if (item.Quantity <= _itemQuantityNumeric.Maximum)
            {
                _itemQuantityNumeric.Value = item.Quantity;
            }
        }

        private bool EnsureCurrentOrder()
        {
            if (_currentOrder == null)
            {
                MessageBox.Show("Hap ose ngarko nje porosi.", "Porosite", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            return true;
        }

        private bool CreateOrderFromSelectedTable()
        {
            if (_tablesGrid.CurrentRow == null || _tablesGrid.CurrentRow.DataBoundItem == null)
            {
                MessageBox.Show("Zgjidh tavolinen dhe pastaj shto artikullin.", "Porosite", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            if (!_currentUser.StaffId.HasValue)
            {
                MessageBox.Show("Perdoruesi nuk eshte i lidhur me staf.", "Porosite", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            RestaurantTable table = (RestaurantTable)_tablesGrid.CurrentRow.DataBoundItem;
            try
            {
                _currentOrder = _orderService.GetOpenOrderForTable(table.TableId);
                if (_currentOrder == null)
                {
                    _currentOrder = _orderService.CreateOrder(table.TableId, _currentUser.StaffId.Value);
                }

                LoadTablesAndOpenOrders();
                LoadCurrentOrder();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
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

        private static void ColorTableRow(DataGridView grid, int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= grid.Rows.Count)
            {
                return;
            }

            RestaurantTable table = grid.Rows[rowIndex].DataBoundItem as RestaurantTable;
            if (table == null)
            {
                return;
            }

            if (table.Status == TableStatus.Occupied)
            {
                grid.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 231, 226);
            }
            else if (table.Status == TableStatus.Reserved)
            {
                grid.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 245, 210);
            }
            else
            {
                grid.Rows[rowIndex].DefaultCellStyle.BackColor = Color.FromArgb(225, 244, 235);
            }
        }
    }
}
