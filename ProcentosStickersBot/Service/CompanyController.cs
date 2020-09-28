using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using ProcentosStickersBot.Model;
using ProcentosStickersBot.Service.Extensions;

namespace ProcentosStickersBot.Service
{
    public class CompanyController : IDisposable
    {
        private readonly string _historyDataLink;
        private readonly string _onlineDataLink;
        private readonly WebClient _wb;
        private readonly CultureInfo _cultureInfo;

        // This dictionary is used for correct chart building. DO NOT EDIT!!!
        private readonly Dictionary<int, (string Width, string TranslateByX)> _chartSettingsDictionary = new Dictionary<int, (string width, string translateByX)>
        {
            { 4, ("420", "1209")},
            { 5, ("410", "1219")},
            { 6, ("400", "1229")},
            { 7, ("390", "1239")},
            { 8, ("380", "1249")}
        };

        public CompanyController(string historyDataLink, string onlineDataLink, string cultureInfo)
        {
            _wb = new WebClient();
            _historyDataLink = historyDataLink;
            _onlineDataLink = onlineDataLink;
            _cultureInfo = CultureInfo.GetCultureInfo(cultureInfo);
        }

        public void Dispose()
        {
            _wb.Dispose();
        }

        public async Task<Company> FillCompanyAsync(string ticker)
        {
            var (historyPrice, historyDate) = await GetPriceAndDateAsync(ticker, -1, true);
            var (onlinePrice, onlineDate) = await GetPriceAndDateAsync(ticker, 0);
            var percentChangeForYear = (onlinePrice - historyPrice) / historyPrice * 100.0;
            var historyDataSet = await GetHistoryDataSetAsync(ticker);

            var company =  new Company
            {
                CurrentPrice = DeleteZero(onlinePrice.ToString("F3")),
                PercentChangeForYear = percentChangeForYear > 0
                    ? DeleteZero($"+ {percentChangeForYear:F}")
                    : DeleteZero(percentChangeForYear.ToString("F")),
                HistoryDataSet = historyDataSet,
                StickerSettings = new StickerSettings()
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

            company.StickerSettings.ChartWidth = _chartSettingsDictionary[maxLength].Width;
            company.StickerSettings.ChartTranslateByX = _chartSettingsDictionary[maxLength].TranslateByX;

            return company;
        }

        private async Task<List<(DateTime Date, double Price)>> GetHistoryDataSetAsync(string ticker)
        {
            var historyDataSet = new List<(DateTime date, double price)>();

            var (onlinePrice, onlineDate) = await GetPriceAndDateAsync(ticker, 0);
            var stopDate = onlineDate.AddDays(-1);
            while (stopDate.DayOfWeek == DayOfWeek.Saturday || stopDate.DayOfWeek == DayOfWeek.Sunday)
            {
                stopDate = stopDate.AddDays(-1);
            }

            var startDate = DateTimeExtensions.Now().AddYears(-1);
            while (startDate.DayOfWeek == DayOfWeek.Saturday || startDate.DayOfWeek == DayOfWeek.Sunday)
            {
                startDate = startDate.AddDays(1);
            }

            while (startDate.Date < stopDate.Date)
            {
                var link = _historyDataLink
                    .Replace("[name]", ticker)
                    .Replace("[from]", startDate.ToString("yy-MM-dd"))
                    .Replace("[till]", stopDate.ToString("yy-MM-dd"));

                var json = await DownloadStringAsync(link);

                var data = JObject.Parse(json);
                var array = (JArray)data["history"]["data"];

                historyDataSet.AddRange(array
                    .Where(w => w[1].Value<DateTime>() != startDate && w[11].Type != JTokenType.Null)
                    .Select(s => (s[1].Value<DateTime>(), s[11].Value<double>())));

                if (historyDataSet.Last().date == startDate)
                {
                    break;
                }

                startDate = historyDataSet.Last().date;
            }

            historyDataSet.Add((onlineDate, onlinePrice));

            return historyDataSet;
        }

        private async Task<(double price, DateTime date)> GetPriceAndDateAsync(string ticker, int addYears, bool isHistory = false)
        {
            var loop = true;
            var value = string.Empty;
            var date = DateTimeExtensions.Now().AddYears(addYears);

            while (loop)
            {
                while (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
                {
                    date = isHistory ? date.AddDays(1) : date.AddDays(-1);
                }

                var link = (isHistory ? _historyDataLink : _onlineDataLink)
                    .Replace("[name]", ticker)
                    .Replace("[from]", date.ToString("yy-MM-dd"))
                    .Replace("[till]", date.ToString("yy-MM-dd"));

                var json = await DownloadStringAsync(link);

                var data = JObject.Parse(json);

                // When, for example, monday is weekend
                if ((data.ContainsKey("history") && !data["history"]["data"].HasValues) ||
                    (data.ContainsKey("candles") && !data["candles"]["data"].HasValues))
                {
                    date = isHistory ? date.AddDays(1) : date.AddDays(-1);
                    continue;
                }

                value = isHistory ? data["history"]["data"].First[11].ToString() : data["candles"]["data"].Last[1].ToString();

                loop = false;
            }


            return (Convert.ToDouble(value), date);
        }

        private async Task<string> DownloadStringAsync(string link)
        {
            while (true)
            {
                try
                {
                    var json = await _wb.DownloadStringTaskAsync(link);
                    if (!string.IsNullOrEmpty(json))
                    {
                        return json;
                    }
                }
                catch
                {
                    // ignored
                }
            }
        }

        // 2,300 -> 2,3 && 2,000 -> 2,0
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
            return list.Select(str => str.Length).Concat(new[] { 0 }).Max();
        }
    }
}
