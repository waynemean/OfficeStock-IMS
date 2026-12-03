namespace InventoryManager.Models
{
    public class InventoryBalance
    {
        public int ProductId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public double Quantity { get; set; }
        public string UpdatedAt { get; set; }
    }
}
