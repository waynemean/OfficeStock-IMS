namespace InventoryManager.Models
{
    public class Department
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Contact { get; set; }
        public string Phone { get; set; }
        public string Remark { get; set; }
        public bool Enabled { get; set; }
        public string CreatedAt { get; set; }
    }
}
