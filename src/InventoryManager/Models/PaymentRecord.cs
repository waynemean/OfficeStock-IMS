namespace InventoryManager.Models
{
    public class PaymentRecord
    {
        public int Id { get; set; }
        public string Type { get; set; }
        public int PartyId { get; set; }
        public string PartyName { get; set; }
        public double Amount { get; set; }
        public int? AccountId { get; set; }
        public string ReferenceNo { get; set; }
        public string Remark { get; set; }
        public string CreatedAt { get; set; }
    }
}
