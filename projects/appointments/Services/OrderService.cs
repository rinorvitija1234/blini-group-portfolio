using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using RestaurantManagementSystem.DataAccess;
using RestaurantManagementSystem.Models;

namespace RestaurantManagementSystem.Services
{
    public class OrderService
    {
        public Order GetOpenOrderForTable(int tableId)
        {
            const string sql = @"
SELECT TOP 1 o.OrderId, o.TableId, o.StaffId, t.TableNumber, s.FullName AS WaiterName,
       o.Status, o.OpenedAt, o.ClosedAt, o.TotalAmount
FROM dbo.Orders o
INNER JOIN dbo.RestaurantTables t ON t.TableId = o.TableId
INNER JOIN dbo.Staff s ON s.StaffId = o.StaffId
WHERE o.TableId = @TableId AND o.Status = N'Open'
ORDER BY o.OpenedAt DESC";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null, Database.Parameter("@TableId", tableId)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                return reader.Read() ? MapOrder(reader) : null;
            }
        }

        public IList<Order> GetOpenOrders()
        {
            List<Order> orders = new List<Order>();
            const string sql = @"
SELECT o.OrderId, o.TableId, o.StaffId, t.TableNumber, s.FullName AS WaiterName,
       o.Status, o.OpenedAt, o.ClosedAt, o.TotalAmount
FROM dbo.Orders o
INNER JOIN dbo.RestaurantTables t ON t.TableId = o.TableId
INNER JOIN dbo.Staff s ON s.StaffId = o.StaffId
WHERE o.Status = N'Open'
ORDER BY o.OpenedAt DESC";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    orders.Add(MapOrder(reader));
                }
            }

            return orders;
        }

        public Order GetOrderById(int orderId)
        {
            const string sql = @"
SELECT o.OrderId, o.TableId, o.StaffId, t.TableNumber, s.FullName AS WaiterName,
       o.Status, o.OpenedAt, o.ClosedAt, o.TotalAmount
FROM dbo.Orders o
INNER JOIN dbo.RestaurantTables t ON t.TableId = o.TableId
INNER JOIN dbo.Staff s ON s.StaffId = o.StaffId
WHERE o.OrderId = @OrderId";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null, Database.Parameter("@OrderId", orderId)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                return reader.Read() ? MapOrder(reader) : null;
            }
        }

        public Order CreateOrder(int tableId, int staffId)
        {
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    EnsureNoOpenOrderForTable(connection, transaction, tableId);

                    const string insertSql = @"
INSERT INTO dbo.Orders (TableId, StaffId, Status)
VALUES (@TableId, @StaffId, N'Open');
SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    int orderId;
                    using (SqlCommand command = Database.CreateCommand(
                        insertSql,
                        connection,
                        transaction,
                        Database.Parameter("@TableId", tableId),
                        Database.Parameter("@StaffId", staffId)))
                    {
                        orderId = Convert.ToInt32(command.ExecuteScalar());
                    }

                    SetTableStatus(connection, transaction, tableId, TableStatus.Occupied);
                    transaction.Commit();
                    return GetOrderById(orderId);
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public IList<OrderItem> GetOrderItems(int orderId)
        {
            List<OrderItem> items = new List<OrderItem>();
            const string sql = @"
SELECT oi.OrderItemId, oi.OrderId, oi.ProductId, p.Name AS ProductName, oi.Quantity, oi.UnitPrice
FROM dbo.OrderItems oi
INNER JOIN dbo.Products p ON p.ProductId = oi.ProductId
WHERE oi.OrderId = @OrderId
ORDER BY oi.OrderItemId";

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlCommand command = Database.CreateCommand(sql, connection, null, Database.Parameter("@OrderId", orderId)))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(MapOrderItem(reader));
                }
            }

            return items;
        }

        public void AddItem(int orderId, int productId, int quantity)
        {
            if (quantity <= 0)
            {
                throw new InvalidOperationException("Sasia duhet te jete me e madhe se zero.");
            }

            using (SqlConnection connection = Database.OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    EnsureOrderIsOpen(connection, transaction, orderId);
                    decimal price = GetProductPrice(connection, transaction, productId);
                    int existingItemId = GetExistingItemId(connection, transaction, orderId, productId);

                    if (existingItemId == 0)
                    {
                        const string insertSql = @"
INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice)
VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice)";
                        using (SqlCommand command = Database.CreateCommand(
                            insertSql,
                            connection,
                            transaction,
                            Database.Parameter("@OrderId", orderId),
                            Database.Parameter("@ProductId", productId),
                            Database.Parameter("@Quantity", quantity),
                            Database.Parameter("@UnitPrice", price)))
                        {
                            command.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (SqlCommand command = Database.CreateCommand(
                            "UPDATE dbo.OrderItems SET Quantity = Quantity + @Quantity WHERE OrderItemId = @OrderItemId",
                            connection,
                            transaction,
                            Database.Parameter("@Quantity", quantity),
                            Database.Parameter("@OrderItemId", existingItemId)))
                        {
                            command.ExecuteNonQuery();
                        }
                    }

                    RecalculateOrderTotal(connection, transaction, orderId);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public void UpdateItemQuantity(int orderItemId, int quantity)
        {
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int orderId = GetOrderIdForItem(connection, transaction, orderItemId);
                    EnsureOrderIsOpen(connection, transaction, orderId);

                    if (quantity <= 0)
                    {
                        DeleteOrderItem(connection, transaction, orderItemId);
                    }
                    else
                    {
                        using (SqlCommand command = Database.CreateCommand(
                            "UPDATE dbo.OrderItems SET Quantity = @Quantity WHERE OrderItemId = @OrderItemId",
                            connection,
                            transaction,
                            Database.Parameter("@Quantity", quantity),
                            Database.Parameter("@OrderItemId", orderItemId)))
                        {
                            command.ExecuteNonQuery();
                        }
                    }

                    RecalculateOrderTotal(connection, transaction, orderId);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public void RemoveItem(int orderItemId)
        {
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int orderId = GetOrderIdForItem(connection, transaction, orderItemId);
                    EnsureOrderIsOpen(connection, transaction, orderId);
                    DeleteOrderItem(connection, transaction, orderItemId);
                    RecalculateOrderTotal(connection, transaction, orderId);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public void TransferOrder(int orderId, int newTableId)
        {
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int oldTableId = GetTableIdForOrder(connection, transaction, orderId);
                    if (oldTableId == newTableId)
                    {
                        transaction.Commit();
                        return;
                    }

                    EnsureOrderIsOpen(connection, transaction, orderId);
                    EnsureNoOpenOrderForTable(connection, transaction, newTableId);

                    using (SqlCommand command = Database.CreateCommand(
                        "UPDATE dbo.Orders SET TableId = @NewTableId WHERE OrderId = @OrderId",
                        connection,
                        transaction,
                        Database.Parameter("@NewTableId", newTableId),
                        Database.Parameter("@OrderId", orderId)))
                    {
                        command.ExecuteNonQuery();
                    }

                    SetTableStatus(connection, transaction, oldTableId, TableStatus.Free);
                    SetTableStatus(connection, transaction, newTableId, TableStatus.Occupied);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public Payment PayOrder(int orderId, decimal amountPaid, string paymentMethod)
        {
            using (SqlConnection connection = Database.OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    EnsureOrderIsOpen(connection, transaction, orderId);
                    int tableId = GetTableIdForOrder(connection, transaction, orderId);
                    decimal total = GetCurrentTotal(connection, transaction, orderId);

                    if (total <= 0)
                    {
                        throw new InvalidOperationException("Porosia nuk ka artikuj.");
                    }

                    if (amountPaid < total)
                    {
                        throw new InvalidOperationException("Shuma e paguar eshte me e vogel se totali.");
                    }

                    decimal change = amountPaid - total;
                    const string insertSql = @"
INSERT INTO dbo.Payments (OrderId, TotalAmount, AmountPaid, ChangeAmount, PaymentMethod)
VALUES (@OrderId, @TotalAmount, @AmountPaid, @ChangeAmount, @PaymentMethod);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    int paymentId;
                    using (SqlCommand command = Database.CreateCommand(
                        insertSql,
                        connection,
                        transaction,
                        Database.Parameter("@OrderId", orderId),
                        Database.Parameter("@TotalAmount", total),
                        Database.Parameter("@AmountPaid", amountPaid),
                        Database.Parameter("@ChangeAmount", change),
                        Database.Parameter("@PaymentMethod", string.IsNullOrWhiteSpace(paymentMethod) ? "Cash" : paymentMethod)))
                    {
                        paymentId = Convert.ToInt32(command.ExecuteScalar());
                    }

                    using (SqlCommand command = Database.CreateCommand(
                        "UPDATE dbo.Orders SET Status = N'Paid', ClosedAt = GETDATE(), TotalAmount = @TotalAmount WHERE OrderId = @OrderId",
                        connection,
                        transaction,
                        Database.Parameter("@TotalAmount", total),
                        Database.Parameter("@OrderId", orderId)))
                    {
                        command.ExecuteNonQuery();
                    }

                    SetTableStatus(connection, transaction, tableId, TableStatus.Free);
                    transaction.Commit();

                    return new Payment
                    {
                        PaymentId = paymentId,
                        OrderId = orderId,
                        TotalAmount = total,
                        AmountPaid = amountPaid,
                        ChangeAmount = change,
                        PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "Cash" : paymentMethod,
                        PaidAt = DateTime.Now
                    };
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private static Order MapOrder(SqlDataReader reader)
        {
            OrderStatus status;
            if (!Enum.TryParse(reader.GetStringValue("Status"), out status))
            {
                status = OrderStatus.Open;
            }

            return new Order
            {
                OrderId = reader.GetInt32Value("OrderId"),
                TableId = reader.GetInt32Value("TableId"),
                StaffId = reader.GetInt32Value("StaffId"),
                TableNumber = reader.GetStringValue("TableNumber"),
                WaiterName = reader.GetStringValue("WaiterName"),
                Status = status,
                OpenedAt = reader.GetDateTimeValue("OpenedAt"),
                ClosedAt = reader.GetNullableDateTime("ClosedAt"),
                TotalAmount = reader.GetDecimalValue("TotalAmount")
            };
        }

        private static OrderItem MapOrderItem(SqlDataReader reader)
        {
            return new OrderItem
            {
                OrderItemId = reader.GetInt32Value("OrderItemId"),
                OrderId = reader.GetInt32Value("OrderId"),
                ProductId = reader.GetInt32Value("ProductId"),
                ProductName = reader.GetStringValue("ProductName"),
                Quantity = reader.GetInt32Value("Quantity"),
                UnitPrice = reader.GetDecimalValue("UnitPrice")
            };
        }

        private static void EnsureNoOpenOrderForTable(SqlConnection connection, SqlTransaction transaction, int tableId)
        {
            using (SqlCommand command = Database.CreateCommand(
                "SELECT COUNT(1) FROM dbo.Orders WHERE TableId = @TableId AND Status = N'Open'",
                connection,
                transaction,
                Database.Parameter("@TableId", tableId)))
            {
                if (Convert.ToInt32(command.ExecuteScalar()) > 0)
                {
                    throw new InvalidOperationException("Tavolina ka porosi aktive.");
                }
            }
        }

        private static void EnsureOrderIsOpen(SqlConnection connection, SqlTransaction transaction, int orderId)
        {
            using (SqlCommand command = Database.CreateCommand(
                "SELECT COUNT(1) FROM dbo.Orders WHERE OrderId = @OrderId AND Status = N'Open'",
                connection,
                transaction,
                Database.Parameter("@OrderId", orderId)))
            {
                if (Convert.ToInt32(command.ExecuteScalar()) == 0)
                {
                    throw new InvalidOperationException("Porosia nuk eshte aktive.");
                }
            }
        }

        private static decimal GetProductPrice(SqlConnection connection, SqlTransaction transaction, int productId)
        {
            using (SqlCommand command = Database.CreateCommand(
                "SELECT Price FROM dbo.Products WHERE ProductId = @ProductId AND IsActive = 1",
                connection,
                transaction,
                Database.Parameter("@ProductId", productId)))
            {
                object value = command.ExecuteScalar();
                if (value == null || value == DBNull.Value)
                {
                    throw new InvalidOperationException("Artikulli nuk u gjet ose nuk eshte aktiv.");
                }

                return Convert.ToDecimal(value);
            }
        }

        private static int GetExistingItemId(SqlConnection connection, SqlTransaction transaction, int orderId, int productId)
        {
            using (SqlCommand command = Database.CreateCommand(
                "SELECT TOP 1 OrderItemId FROM dbo.OrderItems WHERE OrderId = @OrderId AND ProductId = @ProductId",
                connection,
                transaction,
                Database.Parameter("@OrderId", orderId),
                Database.Parameter("@ProductId", productId)))
            {
                object value = command.ExecuteScalar();
                return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
            }
        }

        private static int GetOrderIdForItem(SqlConnection connection, SqlTransaction transaction, int orderItemId)
        {
            using (SqlCommand command = Database.CreateCommand(
                "SELECT OrderId FROM dbo.OrderItems WHERE OrderItemId = @OrderItemId",
                connection,
                transaction,
                Database.Parameter("@OrderItemId", orderItemId)))
            {
                object value = command.ExecuteScalar();
                if (value == null || value == DBNull.Value)
                {
                    throw new InvalidOperationException("Artikulli i porosise nuk u gjet.");
                }

                return Convert.ToInt32(value);
            }
        }

        private static int GetTableIdForOrder(SqlConnection connection, SqlTransaction transaction, int orderId)
        {
            using (SqlCommand command = Database.CreateCommand(
                "SELECT TableId FROM dbo.Orders WHERE OrderId = @OrderId",
                connection,
                transaction,
                Database.Parameter("@OrderId", orderId)))
            {
                object value = command.ExecuteScalar();
                if (value == null || value == DBNull.Value)
                {
                    throw new InvalidOperationException("Porosia nuk u gjet.");
                }

                return Convert.ToInt32(value);
            }
        }

        private static decimal GetCurrentTotal(SqlConnection connection, SqlTransaction transaction, int orderId)
        {
            using (SqlCommand command = Database.CreateCommand(
                "SELECT ISNULL(SUM(Quantity * UnitPrice), 0) FROM dbo.OrderItems WHERE OrderId = @OrderId",
                connection,
                transaction,
                Database.Parameter("@OrderId", orderId)))
            {
                return Convert.ToDecimal(command.ExecuteScalar());
            }
        }

        private static void RecalculateOrderTotal(SqlConnection connection, SqlTransaction transaction, int orderId)
        {
            decimal total = GetCurrentTotal(connection, transaction, orderId);
            using (SqlCommand command = Database.CreateCommand(
                "UPDATE dbo.Orders SET TotalAmount = @TotalAmount WHERE OrderId = @OrderId",
                connection,
                transaction,
                Database.Parameter("@TotalAmount", total),
                Database.Parameter("@OrderId", orderId)))
            {
                command.ExecuteNonQuery();
            }
        }

        private static void DeleteOrderItem(SqlConnection connection, SqlTransaction transaction, int orderItemId)
        {
            using (SqlCommand command = Database.CreateCommand(
                "DELETE FROM dbo.OrderItems WHERE OrderItemId = @OrderItemId",
                connection,
                transaction,
                Database.Parameter("@OrderItemId", orderItemId)))
            {
                command.ExecuteNonQuery();
            }
        }

        private static void SetTableStatus(SqlConnection connection, SqlTransaction transaction, int tableId, TableStatus status)
        {
            using (SqlCommand command = Database.CreateCommand(
                "UPDATE dbo.RestaurantTables SET Status = @Status WHERE TableId = @TableId",
                connection,
                transaction,
                Database.Parameter("@Status", status.ToString()),
                Database.Parameter("@TableId", tableId)))
            {
                command.ExecuteNonQuery();
            }
        }
    }
}
