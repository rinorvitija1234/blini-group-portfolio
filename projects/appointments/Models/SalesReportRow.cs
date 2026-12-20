using System;

namespace RestaurantManagementSystem.Models
{
    public class SalesReportRow
    {
        public DateTime PeriodDate { get; set; }
        public int OrderCount { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}
