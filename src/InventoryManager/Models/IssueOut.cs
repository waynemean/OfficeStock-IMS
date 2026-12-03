using System.Collections.Generic;

namespace InventoryManager.Models
{
    public class IssueOut
    {
        public int Id { get; set; }
        public string OutNo { get; set; }
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public double TotalQuantity { get; set; }
        public string Operator { get; set; }
        public string Receiver { get; set; }
        public int? ReceiverId { get; set; }
        public string Remark { get; set; }
        public string CreatedAt { get; set; }
        public List<IssueOutItem> Items { get; set; }

        public IssueOut()
        {
            Items = new List<IssueOutItem>();
        }
    }
}
