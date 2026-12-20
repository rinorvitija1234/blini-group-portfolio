using System;
using System.Drawing;
using System.Windows.Forms;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms.Admin
{
    public class TablesForm : Form
    {
        private readonly TableService _tableService = new TableService();
        private DataGridView _grid;
        private TextBox _numberTextBox;
        private NumericUpDown _capacityNumeric;
        private ComboBox _statusComboBox;
        private TextBox _notesTextBox;
        private CheckBox _activeCheckBox;
        private int _selectedTableId;

        public TablesForm()
        {
            BuildLayout();
            LoadTables();
        }

        private void BuildLayout()
        {
            Text = "Menaxhimi i tavolinave";
            StartPosition = FormStartPosition.CenterParent;
            UiHelper.ApplyFormTheme(this);
            Size = new Size(850, 520);
            MinimumSize = new Size(760, 480);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 2;
            root.RowCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

            _grid = new DataGridView();
            _grid.Dock = DockStyle.Fill;
            UiHelper.ConfigureGrid(_grid);
            _grid.SelectionChanged += delegate { FillFromSelection(); };
            _grid.CellFormatting += delegate(object sender, DataGridViewCellFormattingEventArgs e) { ColorTableRow(_grid, e.RowIndex); };
            root.Controls.Add(_grid, 0, 0);

            TableLayoutPanel form = new TableLayoutPanel();
            form.Dock = DockStyle.Fill;
            form.RowCount = 12;
            form.ColumnCount = 1;
            form.Padding = new Padding(12, 0, 0, 0);
            root.Controls.Add(form, 1, 0);

            form.Controls.Add(UiHelper.CreateHeader("Tavolina"), 0, 0);
            form.Controls.Add(UiHelper.CreateLabel("Numri"), 0, 1);
            _numberTextBox = UiHelper.CreateTextBox();
            _numberTextBox.Dock = DockStyle.Top;
            form.Controls.Add(_numberTextBox, 0, 2);

            form.Controls.Add(UiHelper.CreateLabel("Kapaciteti"), 0, 3);
            _capacityNumeric = new NumericUpDown();
            _capacityNumeric.Minimum = 1;
            _capacityNumeric.Maximum = 100;
            _capacityNumeric.Value = 4;
            _capacityNumeric.Dock = DockStyle.Top;
            form.Controls.Add(_capacityNumeric, 0, 4);

            form.Controls.Add(UiHelper.CreateLabel("Statusi"), 0, 5);
            _statusComboBox = new ComboBox();
            _statusComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _statusComboBox.DataSource = Enum.GetValues(typeof(TableStatus));
            _statusComboBox.Dock = DockStyle.Top;
            form.Controls.Add(_statusComboBox, 0, 6);

            form.Controls.Add(UiHelper.CreateLabel("Shenime"), 0, 7);
            _notesTextBox = UiHelper.CreateTextBox();
            _notesTextBox.Dock = DockStyle.Top;
            form.Controls.Add(_notesTextBox, 0, 8);

            _activeCheckBox = new CheckBox();
            _activeCheckBox.Text = "Aktive";
            _activeCheckBox.Checked = true;
            _activeCheckBox.Margin = new Padding(4, 8, 4, 4);
            form.Controls.Add(_activeCheckBox, 0, 9);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Top;
            buttons.AutoSize = true;
            form.Controls.Add(buttons, 0, 10);

            Button saveButton = UiHelper.CreateButton("Ruaj");
            saveButton.Click += delegate { SaveTable(); };
            buttons.Controls.Add(saveButton);

            Button newButton = UiHelper.CreateSecondaryButton("E re");
            newButton.Click += delegate { ClearForm(); };
            buttons.Controls.Add(newButton);

            Button deleteButton = UiHelper.CreateDangerButton("Fshi");
            deleteButton.Click += delegate { DeleteTable(); };
            buttons.Controls.Add(deleteButton);

            Controls.Add(root);
        }

        private void LoadTables()
        {
            _grid.DataSource = _tableService.GetTables(false);
            UiHelper.HideColumns(_grid, "TableId");
        }

        private void FillFromSelection()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.DataBoundItem == null)
            {
                return;
            }

            RestaurantTable table = (RestaurantTable)_grid.CurrentRow.DataBoundItem;
            _selectedTableId = table.TableId;
            _numberTextBox.Text = table.TableNumber;
            _capacityNumeric.Value = table.Capacity;
            _statusComboBox.SelectedItem = table.Status;
            _notesTextBox.Text = table.Notes;
            _activeCheckBox.Checked = table.IsActive;
        }

        private void SaveTable()
        {
            if (string.IsNullOrWhiteSpace(_numberTextBox.Text))
            {
                MessageBox.Show("Vendos numrin e tavolines.", "Tavolina", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                RestaurantTable table = new RestaurantTable
                {
                    TableId = _selectedTableId,
                    TableNumber = _numberTextBox.Text.Trim(),
                    Capacity = (int)_capacityNumeric.Value,
                    Status = (TableStatus)_statusComboBox.SelectedItem,
                    Notes = _notesTextBox.Text.Trim(),
                    IsActive = _activeCheckBox.Checked
                };

                _tableService.SaveTable(table);
                LoadTables();
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteTable()
        {
            if (_selectedTableId == 0)
            {
                return;
            }

            if (MessageBox.Show("A deshiron ta fshish/deaktivizosh tavolinen?", "Tavolina", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _tableService.DeleteTable(_selectedTableId);
                LoadTables();
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearForm()
        {
            _selectedTableId = 0;
            _numberTextBox.Clear();
            _capacityNumeric.Value = 4;
            _statusComboBox.SelectedItem = TableStatus.Free;
            _notesTextBox.Clear();
            _activeCheckBox.Checked = true;
            _grid.ClearSelection();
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

            Color backColor = Color.White;
            if (!table.IsActive)
            {
                backColor = Color.FromArgb(235, 235, 235);
            }
            else if (table.Status == TableStatus.Occupied)
            {
                backColor = Color.FromArgb(255, 231, 226);
            }
            else if (table.Status == TableStatus.Reserved)
            {
                backColor = Color.FromArgb(255, 245, 210);
            }
            else if (table.Status == TableStatus.Free)
            {
                backColor = Color.FromArgb(225, 244, 235);
            }

            grid.Rows[rowIndex].DefaultCellStyle.BackColor = backColor;
        }
    }
}
