using System.Data;
using InventoryManager.Data;

namespace InventoryManager.Services
{
    public static class ReportService
    {
        public static DataTable GetLedger(string keyword)
        {
            return ReportRepository.GetLedger(keyword);
        }

        public static DataTable GetFlow(string fromDate, string toDate, string keyword)
        {
            return ReportRepository.GetFlow(fromDate, toDate, keyword);
        }

        public static DataTable GetSummary(string fromDate, string toDate)
        {
            return ReportRepository.GetSummary(fromDate, toDate);
        }

        public static DataTable GetDepartmentConsumption(string fromDate, string toDate)
        {
            return IssueOutService.GetDepartmentConsumption(fromDate, toDate);
        }
    }
}
