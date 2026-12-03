namespace InventoryManager.Models
{
    public class StockTakeItem
    {
        public int Id { get; set; }
        public int TakeId { get; set; }
        public int ProductId { get; set; }
        public string ProductCode { get; set; }
        public string ProductName { get; set; }
        public string Unit { get; set; }
        public double SystemQty { get; set; }
        public double ActualQty { get; set; }
        public double Difference { get; set; }
        public string Remark { get; set; }
    }
}
