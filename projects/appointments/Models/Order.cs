using System;

namespace RestaurantManagementSystem.Models
{
    public class Order
    {
        public int OrderId { get; set; }
        public int TableId { get; set; }
        public int StaffId { get; set; }
        public string TableNumber { get; set; }
        public string WaiterName { get; set; }
        public OrderStatus Status { get; set; }
        public DateTime OpenedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
