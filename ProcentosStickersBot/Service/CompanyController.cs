using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using ProcentosStickersBot.Model;
using ProcentosStickersBot.Service.Extensions;

namespace ProcentosStickersBot.Service
{
    public class CompanyController
    {
        private readonly CultureInfo _cultureInfo;
        private readonly ApiController _apiController;

        // This dictionary is used for correct chart building. DO NOT EDIT!!!
        private readonly Dictionary<int, (string Width, string TranslateByX)> _chartSettings = new Dictionary<int, (string width, string translateByX)>
        {
            { 3, ("430", "1199")},
            { 4, ("420", "1209")},
            { 5, ("410", "1219")},
            { 6, ("400", "1229")},
            { 7, ("390", "1239")},
            { 8, ("380", "1249")}
        };

        public CompanyController(string cultureInfo, ApiController apiController)
        {
            _cultureInfo = CultureInfo.GetCultureInfo(cultureInfo);
            _apiController = apiController;
        }

        public async Task<Company> FillCompanyAsync(string apiKey, string ticker)
        {
            var (onlinePrice, onlineDate) = await _apiController.GetPriceAndDateAsync(apiKey, ticker, DateTime.UtcNow.ToCurrentTimeZone());

            var historyDataSet = await _apiController.GetHistoryDataSetAsync(apiKey, ticker, onlineDate.AddYears(-1), onlineDate.AddDays(-1));
            historyDataSet.Add((onlineDate, onlinePrice));

            var historyPrice = historyDataSet.First().Price;
            var percentChangeForYear = (onlinePrice - historyPrice) / historyPrice * 100.0;

            var company =  new Company
            {
                CurrentPrice = DeleteZero(onlinePrice.ToString("F3")),
                PercentChangeForYear = percentChangeForYear > 0
                    ? DeleteZero($"+ {percentChangeForYear:F}")
                    : DeleteZero(percentChangeForYear.ToString("F")),
                HistoryDataSet = historyDataSet,
                StickerSettings = new StickerSettings
                {
                    DateLabel = onlineDate.ToString("dd.MM.yyyy"),
                    TimeLabel = onlineDate.ToString("HH:mm"),
                },
            };

            var sortedHistoryData = historyDataSet.Select(s => s.Price).ToList();
            sortedHistoryData.Sort();
            company.MinPriceForYear = DeleteZero(sortedHistoryData.First().ToString("F"));
            company.MaxPriceForYear = DeleteZero(sortedHistoryData.Last().ToString("F"));
            company.MiddlePriceForYear = DeleteZero(((sortedHistoryData.First() + sortedHistoryData.Last()) / 2.0).ToString("F"));

            company.StickerSettings.MiddleDateLabel = historyDataSet[historyDataSet.Count / 2].Date.ToString("dd MMM", _cultureInfo);
            company.StickerSettings.EndDateLabel = historyDataSet.Last().Date.ToString("dd MMM", _cultureInfo);

            var maxLength = GetMaxStringLength(new List<string>
            {
                company.MinPriceForYear,
                company.MiddlePriceForYear,
                company.MaxPriceForYear
            });

            company.StickerSettings.ChartWidth = _chartSettings[maxLength].Width;
            company.StickerSettings.ChartTranslateByX = _chartSettings[maxLength].TranslateByX;

            return company;
        }

        public async Task<bool> IsTradingDayAsync(string apiKey, string ticker)
        {
            var now = DateTime.UtcNow.ToCurrentTimeZone();
            var (_, date) = await _apiController.GetPriceAndDateAsync(apiKey, ticker, now);

            return date.Date == now.Date;
        }

        // 2,300 -> 2,3 && 2,000 -> 2,0.
        private static string DeleteZero(string value)
        {
            var lastCharacterIndex = value.Length - 1;
            while (value[lastCharacterIndex] == '0' && value[lastCharacterIndex - 1] != ',' && value[lastCharacterIndex - 1] != '.')
            {
                value = value.Remove(lastCharacterIndex, 1);
                --lastCharacterIndex;
            }

            return value.Replace(".", ",").Replace("-", "- ");
        }

        private static int GetMaxStringLength(IEnumerable<string> list)
        {
            return list.Select(str => str.Length).Max();
        }
    }
}
