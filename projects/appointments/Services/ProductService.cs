using System.Collections.Generic;
using System.Data.SqlClient;
using RestaurantManagementSystem.DataAccess;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services
{
    public class ProductService
    {
        public IList<Category> GetCategories(bool onlyActive)
        {
            List<Category> categories = new List<Category>();
            const string sql = @"
SELECT CategoryId, Name, DisplayOrder, IsActive
FROM dbo.Categories
WHERE (@OnlyActive = 0 OR IsActive = 1)
ORDER BY DisplayOrder, Name";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null, Database.Parameter("@OnlyActive", onlyActive)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    categories.Add(new Category
                    {
                        CategoryId = reader.GetInt32Value("CategoryId"),
                        Name = reader.GetStringValue("Name"),
                        DisplayOrder = reader.GetInt32Value("DisplayOrder"),
                        IsActive = reader.GetBooleanValue("IsActive")
                    });
                }
            }

            return categories;
        }

        public void SaveCategory(Category category)
        {
            if (category.CategoryId == 0)
            {
                Database.ExecuteNonQuery(
                    "INSERT INTO dbo.Categories (Name, DisplayOrder, IsActive) VALUES (@Name, @DisplayOrder, @IsActive)",
                    Database.Parameter("@Name", category.Name),
                    Database.Parameter("@DisplayOrder", category.DisplayOrder),
                    Database.Parameter("@IsActive", category.IsActive));
            }
            else
            {
                Database.ExecuteNonQuery(
                    "UPDATE dbo.Categories SET Name = @Name, DisplayOrder = @DisplayOrder, IsActive = @IsActive WHERE CategoryId = @CategoryId",
                    Database.Parameter("@Name", category.Name),
                    Database.Parameter("@DisplayOrder", category.DisplayOrder),
                    Database.Parameter("@IsActive", category.IsActive),
                    Database.Parameter("@CategoryId", category.CategoryId));
            }
        }

        public void DeleteCategory(int categoryId)
        {
            Database.ExecuteNonQuery(
                "UPDATE dbo.Categories SET IsActive = 0 WHERE CategoryId = @CategoryId",
                Database.Parameter("@CategoryId", categoryId));
        }

        public IList<Product> GetProducts(bool onlyActive)
        {
            List<Product> products = new List<Product>();
            const string sql = @"
SELECT p.ProductId, p.CategoryId, c.Name AS CategoryName, p.Name, p.Price, p.IsActive
FROM dbo.Products p
INNER JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
WHERE (@OnlyActive = 0 OR (p.IsActive = 1 AND c.IsActive = 1))
ORDER BY c.DisplayOrder, c.Name, p.Name";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null, Database.Parameter("@OnlyActive", onlyActive)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    products.Add(MapProduct(reader));
                }
            }

            return products;
        }

        public void SaveProduct(Product product)
        {
            if (product.ProductId == 0)
            {
                Database.ExecuteNonQuery(
                    "INSERT INTO dbo.Products (CategoryId, Name, Price, IsActive) VALUES (@CategoryId, @Name, @Price, @IsActive)",
                    Database.Parameter("@CategoryId", product.CategoryId),
                    Database.Parameter("@Name", product.Name),
                    Database.Parameter("@Price", product.Price),
                    Database.Parameter("@IsActive", product.IsActive));
            }
            else
            {
                Database.ExecuteNonQuery(
                    "UPDATE dbo.Products SET CategoryId = @CategoryId, Name = @Name, Price = @Price, IsActive = @IsActive WHERE ProductId = @ProductId",
                    Database.Parameter("@CategoryId", product.CategoryId),
                    Database.Parameter("@Name", product.Name),
                    Database.Parameter("@Price", product.Price),
                    Database.Parameter("@IsActive", product.IsActive),
                    Database.Parameter("@ProductId", product.ProductId));
            }
        }

        public void DeleteProduct(int productId)
        {
            Database.ExecuteNonQuery(
                "UPDATE dbo.Products SET IsActive = 0 WHERE ProductId = @ProductId",
                Database.Parameter("@ProductId", productId));
        }

        private static Product MapProduct(SqlDataReader reader)
        {
            return new Product
            {
                ProductId = reader.GetInt32Value("ProductId"),
                CategoryId = reader.GetInt32Value("CategoryId"),
                CategoryName = reader.GetStringValue("CategoryName"),
                Name = reader.GetStringValue("Name"),
                Price = reader.GetDecimalValue("Price"),
                IsActive = reader.GetBooleanValue("IsActive")
            };
        }
    }
}
