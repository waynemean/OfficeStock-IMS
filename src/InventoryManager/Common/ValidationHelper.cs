using System;

namespace InventoryManager.Common
{
    public static class ValidationHelper
    {
        public static bool IsEmpty(string value)
        {
            return string.IsNullOrEmpty(value) || value.Trim().Length == 0;
        }

        public static bool IsPositiveNumber(string value)
        {
            double number;
            return double.TryParse(value, out number) && number > 0;
        }

        public static bool IsNonNegativeNumber(string value)
        {
            double number;
            return double.TryParse(value, out number) && number >= 0;
        }

        public static bool IsDate(string value)
        {
            DateTime date;
            return DateTime.TryParse(value, out date);
        }
    }
}
