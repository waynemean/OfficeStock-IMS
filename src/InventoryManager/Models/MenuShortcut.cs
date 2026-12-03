namespace InventoryManager.Models
{
    public class MenuShortcut
    {
        public int Id { get; set; }
        public string Key { get; set; }
        public string Title { get; set; }
        public int SortOrder { get; set; }
        public bool Enabled { get; set; }
    }
}
