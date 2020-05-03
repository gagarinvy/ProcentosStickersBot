using System;
using System.Collections.Generic;

namespace ProcentosStickersBot.Model
{
    public class Company
    {
        public string Name { get; set; }

        public string CurrentPrice { get; set; }

        public string ChangePercentForYear { get; set; }

        public string MinPriceForYear { get; set; }

        public string MiddlePriceForYear { get; set; }

        public string MaxPriceForYear { get; set; }

        public List<(DateTime date, double price)> HistoryDataSet { get; set; }

        public string Emojis { get; set; }

        public StickerSettings StickerSettings { get; set; }
    }
}
