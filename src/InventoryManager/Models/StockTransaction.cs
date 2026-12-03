namespace InventoryManager.Models
{
    public class StockTransaction
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public double Quantity { get; set; }
        public double BeforeQty { get; set; }
        public double AfterQty { get; set; }
        public string Operator { get; set; }
        public string Remark { get; set; }
        public string CreatedAt { get; set; }
    }
}
