using System.Globalization;

namespace HospitalManagementSystem.Helpers
{
    public static class MoneyFormatter
    {
        public static string Format(decimal amount)
        {
            return amount.ToString("0.00", CultureInfo.InvariantCulture) + " EUR";
        }
    }
}
