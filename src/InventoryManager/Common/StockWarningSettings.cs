using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace InventoryManager.Common
{
    [DataContract]
    internal class StockWarningConfig
    {
        [DataMember]
        public double GlobalWarningStock { get; set; }
    }

    /// <summary>
    /// 全局库存预警阈值：商品未单独设置预警值时生效，持久化到 config/settings.json。
    /// </summary>
    public static class StockWarningSettings
    {
        public static event EventHandler ThresholdChanged;

        private static readonly object Sync = new object();
        private static double _globalWarningStock;

        public static double GlobalWarningStock
        {
            get { lock (Sync) { return _globalWarningStock; } }
        }

        public static void Initialize()
        {
            double value = 0;
            try
            {
                if (File.Exists(AppSettings.SettingsConfigPath))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(StockWarningConfig));
                    using (FileStream stream = File.OpenRead(AppSettings.SettingsConfigPath))
                    {
                        StockWarningConfig config = serializer.ReadObject(stream) as StockWarningConfig;
                        if (config != null) value = config.GlobalWarningStock;
                    }
                }
            }
            catch (Exception ex) { AppLogger.Error(ex); }
            lock (Sync) { _globalWarningStock = Normalize(value); }
        }

        public static void SetGlobalWarningStock(double value)
        {
            value = Normalize(value);
            lock (Sync)
            {
                _globalWarningStock = value;
                try
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(StockWarningConfig));
                    using (FileStream stream = File.Create(AppSettings.SettingsConfigPath))
                    {
                        serializer.WriteObject(stream, new StockWarningConfig { GlobalWarningStock = value });
                    }
                }
                catch (Exception ex) { AppLogger.Error(ex); }
            }
            EventHandler handler = ThresholdChanged;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        private static double Normalize(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0) return 0;
            if (value > 999999) return 999999;
            return value;
        }
    }
}
