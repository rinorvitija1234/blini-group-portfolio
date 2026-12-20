namespace RestaurantManagementSystem.Models
{
    public class RestaurantTable
    {
        public int TableId { get; set; }
        public string TableNumber { get; set; }
        public int Capacity { get; set; }
        public TableStatus Status { get; set; }
        public string Notes { get; set; }
        public bool IsActive { get; set; }

        public override string ToString()
        {
            return TableNumber + " (" + Status + ")";
        }
    }
}
