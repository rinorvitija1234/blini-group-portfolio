using System;
using System.Drawing;
using System.Windows.Forms;
using RestaurantManagementSystem.Helpers;
using RestaurantManagementSystem.Models;
using RestaurantManagementSystem.Services;

namespace RestaurantManagementSystem.Forms.Admin
{
    public class ProductsForm : Form
    {
        private readonly ProductService _productService = new ProductService();
        private DataGridView _categoryGrid;
        private DataGridView _productGrid;
        private TextBox _categoryNameTextBox;
        private NumericUpDown _categoryOrderNumeric;
        private CheckBox _categoryActiveCheckBox;
        private ComboBox _productCategoryComboBox;
        private TextBox _productNameTextBox;
        private NumericUpDown _priceNumeric;
        private CheckBox _productActiveCheckBox;
        private int _selectedCategoryId;
        private int _selectedProductId;
        private bool _isLoading;

        public ProductsForm()
        {
            BuildLayout();
            LoadData();
            ClearCategoryForm();
            ClearProductForm();
        }

        private void BuildLayout()
        {
            Text = "Menaxhimi i artikujve";
            StartPosition = FormStartPosition.CenterParent;
            UiHelper.ApplyFormTheme(this);
            Size = new Size(980, 620);
            MinimumSize = new Size(860, 560);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(12);
            root.ColumnCount = 2;
            root.RowCount = 1;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));

            root.Controls.Add(CreateCategoryPanel(), 0, 0);
            root.Controls.Add(CreateProductPanel(), 1, 0);
            Controls.Add(root);
        }

        private Control CreateCategoryPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.RowCount = 8;
            panel.ColumnCount = 1;
            panel.Padding = new Padding(0, 0, 10, 0);

            panel.Controls.Add(UiHelper.CreateHeader("Kategorite"), 0, 0);

            _categoryGrid = new DataGridView();
            _categoryGrid.Height = 210;
            _categoryGrid.Dock = DockStyle.Top;
            UiHelper.ConfigureGrid(_categoryGrid);
            _categoryGrid.SelectionChanged += delegate { FillCategoryFromSelection(); };
            panel.Controls.Add(_categoryGrid, 0, 1);

            panel.Controls.Add(UiHelper.CreateLabel("Emri"), 0, 2);
            _categoryNameTextBox = UiHelper.CreateTextBox();
            _categoryNameTextBox.Dock = DockStyle.Top;
            panel.Controls.Add(_categoryNameTextBox, 0, 3);

            panel.Controls.Add(UiHelper.CreateLabel("Renditja"), 0, 4);
            _categoryOrderNumeric = new NumericUpDown();
            _categoryOrderNumeric.Minimum = 0;
            _categoryOrderNumeric.Maximum = 1000;
            _categoryOrderNumeric.Dock = DockStyle.Top;
            panel.Controls.Add(_categoryOrderNumeric, 0, 5);

            _categoryActiveCheckBox = new CheckBox();
            _categoryActiveCheckBox.Text = "Aktive";
            _categoryActiveCheckBox.Checked = true;
            panel.Controls.Add(_categoryActiveCheckBox, 0, 6);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Top;
            buttons.AutoSize = true;
            panel.Controls.Add(buttons, 0, 7);

            Button saveButton = UiHelper.CreateButton("Ruaj kategori");
            saveButton.Click += delegate { SaveCategory(); };
            buttons.Controls.Add(saveButton);

            Button newButton = UiHelper.CreateSecondaryButton("E re");
            newButton.Click += delegate { ClearCategoryForm(); };
            buttons.Controls.Add(newButton);

            Button deleteButton = UiHelper.CreateDangerButton("Fshi");
            deleteButton.Click += delegate { DeleteCategory(); };
            buttons.Controls.Add(deleteButton);

            return panel;
        }

        private Control CreateProductPanel()
        {
            TableLayoutPanel panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.RowCount = 11;
            panel.ColumnCount = 1;

            panel.Controls.Add(UiHelper.CreateHeader("Artikujt"), 0, 0);

            _productGrid = new DataGridView();
            _productGrid.Height = 240;
            _productGrid.Dock = DockStyle.Top;
            UiHelper.ConfigureGrid(_productGrid);
            _productGrid.SelectionChanged += delegate { FillProductFromSelection(); };
            panel.Controls.Add(_productGrid, 0, 1);

            panel.Controls.Add(UiHelper.CreateLabel("Kategoria"), 0, 2);
            _productCategoryComboBox = new ComboBox();
            _productCategoryComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _productCategoryComboBox.Dock = DockStyle.Top;
            panel.Controls.Add(_productCategoryComboBox, 0, 3);

            panel.Controls.Add(UiHelper.CreateLabel("Emri"), 0, 4);
            _productNameTextBox = UiHelper.CreateTextBox();
            _productNameTextBox.Dock = DockStyle.Top;
            panel.Controls.Add(_productNameTextBox, 0, 5);

            panel.Controls.Add(UiHelper.CreateLabel("Cmimi"), 0, 6);
            _priceNumeric = new NumericUpDown();
            _priceNumeric.DecimalPlaces = 2;
            _priceNumeric.Minimum = 0;
            _priceNumeric.Maximum = 100000;
            _priceNumeric.Increment = 0.10M;
            _priceNumeric.Dock = DockStyle.Top;
            panel.Controls.Add(_priceNumeric, 0, 7);

            _productActiveCheckBox = new CheckBox();
            _productActiveCheckBox.Text = "Aktiv";
            _productActiveCheckBox.Checked = true;
            panel.Controls.Add(_productActiveCheckBox, 0, 8);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Top;
            buttons.AutoSize = true;
            panel.Controls.Add(buttons, 0, 9);

            Button saveButton = UiHelper.CreateButton("Ruaj artikull");
            saveButton.Click += delegate { SaveProduct(); };
            buttons.Controls.Add(saveButton);

            Button newButton = UiHelper.CreateSecondaryButton("I ri");
            newButton.Click += delegate { ClearProductForm(); };
            buttons.Controls.Add(newButton);

            Button deleteButton = UiHelper.CreateDangerButton("Fshi");
            deleteButton.Click += delegate { DeleteProduct(); };
            buttons.Controls.Add(deleteButton);

            return panel;
        }

        private void LoadData()
        {
            _isLoading = true;
            try
            {
                _categoryGrid.DataSource = _productService.GetCategories(false);
                UiHelper.HideColumns(_categoryGrid, "CategoryId");

                _productCategoryComboBox.DataSource = _productService.GetCategories(true);
                _productCategoryComboBox.DisplayMember = "Name";
                _productCategoryComboBox.ValueMember = "CategoryId";

                _productGrid.DataSource = _productService.GetProducts(false);
                UiHelper.HideColumns(_productGrid, "ProductId", "CategoryId");
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void SaveCategory()
        {
            if (string.IsNullOrWhiteSpace(_categoryNameTextBox.Text))
            {
                MessageBox.Show("Vendos emrin e kategorise.", "Kategorite", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _productService.SaveCategory(new Category
                {
                    CategoryId = _selectedCategoryId,
                    Name = _categoryNameTextBox.Text.Trim(),
                    DisplayOrder = (int)_categoryOrderNumeric.Value,
                    IsActive = _categoryActiveCheckBox.Checked
                });
                LoadData();
                ClearCategoryForm();
                MessageBox.Show("Kategoria u ruajt me sukses.", "Kategorite", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveProduct()
        {
            if (_productCategoryComboBox.SelectedValue == null || string.IsNullOrWhiteSpace(_productNameTextBox.Text))
            {
                MessageBox.Show("Vendos kategorine dhe emrin e artikullit.", "Artikujt", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                _productService.SaveProduct(new Product
                {
                    ProductId = _selectedProductId,
                    CategoryId = Convert.ToInt32(_productCategoryComboBox.SelectedValue),
                    Name = _productNameTextBox.Text.Trim(),
                    Price = _priceNumeric.Value,
                    IsActive = _productActiveCheckBox.Checked
                });
                LoadData();
                ClearProductForm();
                MessageBox.Show("Artikulli u ruajt me sukses.", "Artikujt", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteCategory()
        {
            if (_selectedCategoryId == 0)
            {
                return;
            }

            try
            {
                _productService.DeleteCategory(_selectedCategoryId);
                LoadData();
                ClearCategoryForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteProduct()
        {
            if (_selectedProductId == 0)
            {
                return;
            }

            try
            {
                _productService.DeleteProduct(_selectedProductId);
                LoadData();
                ClearProductForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FillCategoryFromSelection()
        {
            if (_isLoading)
            {
                return;
            }

            if (_categoryGrid.CurrentRow == null || _categoryGrid.CurrentRow.DataBoundItem == null)
            {
                return;
            }

            Category category = (Category)_categoryGrid.CurrentRow.DataBoundItem;
            _selectedCategoryId = category.CategoryId;
            _categoryNameTextBox.Text = category.Name;
            _categoryOrderNumeric.Value = category.DisplayOrder;
            _categoryActiveCheckBox.Checked = category.IsActive;
        }

        private void FillProductFromSelection()
        {
            if (_isLoading)
            {
                return;
            }

            if (_productGrid.CurrentRow == null || _productGrid.CurrentRow.DataBoundItem == null)
            {
                return;
            }

            Product product = (Product)_productGrid.CurrentRow.DataBoundItem;
            _selectedProductId = product.ProductId;
            _productCategoryComboBox.SelectedValue = product.CategoryId;
            _productNameTextBox.Text = product.Name;
            _priceNumeric.Value = product.Price;
            _productActiveCheckBox.Checked = product.IsActive;
        }

        private void ClearCategoryForm()
        {
            _selectedCategoryId = 0;
            _categoryNameTextBox.Clear();
            _categoryOrderNumeric.Value = 0;
            _categoryActiveCheckBox.Checked = true;
            _categoryGrid.ClearSelection();
        }

        private void ClearProductForm()
        {
            _selectedProductId = 0;
            _productNameTextBox.Clear();
            _priceNumeric.Value = 0;
            _productActiveCheckBox.Checked = true;
            if (_productCategoryComboBox.Items.Count > 0)
            {
                _productCategoryComboBox.SelectedIndex = 0;
            }

            _productGrid.ClearSelection();
        }
    }
}
