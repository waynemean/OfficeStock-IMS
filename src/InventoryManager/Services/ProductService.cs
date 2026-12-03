using System;
using System.Data;
using InventoryManager.Common;
using InventoryManager.Data;
using InventoryManager.Models;

namespace InventoryManager.Services
{
    public static class ProductService
    {
        public static string Validate(string code, string name, int id)
        {
            if (ValidationHelper.IsEmpty(code)) return "商品编码不能为空。";
            if (ValidationHelper.IsEmpty(name)) return "商品名称不能为空。";
            if (code.Length > 50) return "商品编码过长（最多 50 字符）。";
            if (name.Length > 100) return "商品名称过长（最多 100 字符）。";
            if (ProductRepository.CodeExists(code.Trim(), id)) return "商品编码已存在。";
            return null;
        }

        public static void Save(Product product, bool isNew)
        {
            string error = Validate(product.Code, product.Name, product.Id);
            if (error != null) throw new InvalidOperationException(error);
            if (isNew)
            {
                ProductRepository.Insert(product.Code.Trim(), product.Name.Trim(), product.Spec, product.Unit,
                    product.Category, product.Cost, product.Price, product.WarningStock, product.ImagePath);
                OperationLogRepository.Add(AuthService.CurrentUserName, "新增商品", product.Code + " " + product.Name);
            }
            else
            {
                ProductRepository.Update(product.Id, product.Code.Trim(), product.Name.Trim(), product.Spec, product.Unit,
                    product.Category, product.Cost, product.Price, product.WarningStock, product.ImagePath);
                OperationLogRepository.Add(AuthService.CurrentUserName, "修改商品", product.Code + " " + product.Name);
            }
        }

        public static void SetEnabled(int id, bool enabled)
        {
            string name = ProductRepository.GetName(id);
            ProductRepository.SetEnabled(id, enabled);
            OperationLogRepository.Add(AuthService.CurrentUserName, enabled ? "启用商品" : "停用商品", name);
        }

        public static int ImportFromTable(DataTable table)
        {
            int success = 0;
            for (int i = 0; i < table.Rows.Count; i++)
            {
                DataRow row = table.Rows[i];
                string code = Convert.ToString(row["编码"]);
                string name = Convert.ToString(row["名称"]);
                if (ValidationHelper.IsEmpty(code) || ValidationHelper.IsEmpty(name)) continue;
                if (ProductRepository.CodeExists(code.Trim(), 0)) continue;
                ProductRepository.Insert(code.Trim(), name.Trim(),
                    Convert.ToString(row["规格"]), Convert.ToString(row["单位"]), Convert.ToString(row["分类"]));
                success++;
            }
            OperationLogRepository.Add(AuthService.CurrentUserName, "导入商品", "成功导入 " + success + " 条");
            return success;
        }
    }
}
