using System;
using System.Collections.Generic;

namespace ProcentosStickersBot.Model
{
    public class Company
    {
        public string Name { get; set; }

        public string CurrentPrice { get; set; }

        public string PercentChangeForYear { get; set; }

        public string MinPriceForYear { get; set; }

        public string MiddlePriceForYear { get; set; }

        public string MaxPriceForYear { get; set; }

        public List<(DateTime Date, double Price)> HistoryDataSet { get; set; }

        public string Emojis { get; set; }

        public string CurrencySymbol { get; set; }

        public StickerSettings StickerSettings { get; set; }
    }
}
