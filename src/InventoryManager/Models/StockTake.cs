namespace InventoryManager.Models
{
    public class StockTake
    {
        public int Id { get; set; }
        public string TakeNo { get; set; }
        public string Operator { get; set; }
        public string Remark { get; set; }
        public string Status { get; set; }
        public string CreatedAt { get; set; }
        public string FinishedAt { get; set; }
    }
}
