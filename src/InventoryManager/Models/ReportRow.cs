namespace InventoryManager.Models
{
    public class ReportRow
    {
        public string Code { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Unit { get; set; }
        public double InQuantity { get; set; }
        public double OutQuantity { get; set; }
        public double Balance { get; set; }
        public string Remark { get; set; }
    }
}
