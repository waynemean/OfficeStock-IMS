namespace InventoryManager.Models
{
    public class UserAccount
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Role { get; set; }
        public string PasswordHash { get; set; }
        public string Salt { get; set; }
        public bool Enabled { get; set; }
        public bool MustChangePassword { get; set; }
        public string CreatedAt { get; set; }
    }
}
