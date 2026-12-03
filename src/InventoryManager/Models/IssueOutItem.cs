namespace InventoryManager.Models
{
    public class IssueOutItem
    {
        public int Id { get; set; }
        public int OutId { get; set; }
        public int ProductId { get; set; }
        public string Code { get; set; }
        public string ProductName { get; set; }
        public string Spec { get; set; }
        public string Unit { get; set; }
        public double Quantity { get; set; }
        public double UnitCost { get; set; }
    }
}
