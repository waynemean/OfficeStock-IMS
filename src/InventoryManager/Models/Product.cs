namespace InventoryManager.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Spec { get; set; }
        public string Unit { get; set; }
        public string Category { get; set; }
        public double Cost { get; set; }
        public double Price { get; set; }
        public string ImagePath { get; set; }
        public double WarningStock { get; set; }
        public bool Enabled { get; set; }
        public string CreatedAt { get; set; }
    }
}
