using System.Collections.Generic;
using InventoryManager.Data;
using InventoryManager.Models;

namespace InventoryManager.Services
{
    public static class MenuConfigService
    {
        public static List<MenuShortcut> GetAll() { return MenuConfigRepository.GetAll(); }

        public static void Save(List<MenuShortcut> items) { MenuConfigRepository.Save(items); }

        public static void ResetDefault() { MenuConfigRepository.ResetDefault(); }
    }
}
