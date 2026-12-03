namespace InventoryManager.Models
{
    public class OperationLog
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Action { get; set; }
        public string Detail { get; set; }
        public string CreatedAt { get; set; }
    }
}
