using RestaurantManagementSystem.Helpers;

namespace RestaurantManagementSystem.Models
{
    public class Product
    {
        public int ProductId { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; }

        public override string ToString()
        {
            return Name + " - " + MoneyFormatter.Format(Price);
        }
    }
}
