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

        private readonly Dictionary<int, (string width, string translateByX)> _chartSettingsDictionary =
            new Dictionary<int, (string width, string translateByX)>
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
            var (historyPrice, historyDate) = await GetPriceAndDateAsync(-1, ticker, true);
            var (onlinePrice, onlineDate) = await GetPriceAndDateAsync(0, ticker);
            var changePercentForYear = (onlinePrice - historyPrice) / historyPrice * 100.0;
            var historyDataSet = await GetHistoryDataSetAsync(ticker);

            var company =  new Company
            {
                CurrentPrice = DeleteZero(onlinePrice.ToString("F3")),
                ChangePercentForYear = changePercentForYear > 0
                    ? DeleteZero($"+ {changePercentForYear:F}")
                    : DeleteZero(changePercentForYear.ToString("F")),
                HistoryDataSet = historyDataSet,
                StickerSettings = new StickerSettings()
            };

            var sortedHistoryData = historyDataSet.Select(s => s.price).ToList();
            sortedHistoryData.Sort();
            company.MinPriceForYear = DeleteZero(sortedHistoryData.First().ToString("F"));
            company.MaxPriceForYear = DeleteZero(sortedHistoryData.Last().ToString("F"));
            company.MiddlePriceForYear = DeleteZero(((sortedHistoryData.First() + sortedHistoryData.Last()) / 2.0).ToString("F"));

            company.StickerSettings.DateLabel1 = historyDataSet[historyDataSet.Count / 2].date.ToString("dd MMM", _cultureInfo);
            company.StickerSettings.DateLabel2 = historyDataSet.Last().date.ToString("dd MMM", _cultureInfo);

            var maxLength = GetMaxStringLength(new List<string>
            {
                company.MinPriceForYear,
                company.MiddlePriceForYear,
                company.MaxPriceForYear
            });

            company.StickerSettings.ChartWidth = _chartSettingsDictionary[maxLength].width;
            company.StickerSettings.ChartTranslateByX = _chartSettingsDictionary[maxLength].translateByX;

            return company;
        }

        private async Task<List<(DateTime date, double price)>> GetHistoryDataSetAsync(string ticker)
        {
            var historyDataSet = new List<(DateTime date, double price)>();

            var (onlinePrice, onlineDate) = await GetPriceAndDateAsync(0, ticker);
            var stopDate = onlineDate.AddDays(-1);
            while (stopDate.DayOfWeek == DayOfWeek.Saturday || stopDate.DayOfWeek == DayOfWeek.Sunday)
            {
                stopDate = stopDate.AddDays(-1);
            }

            var startDate = DateTimeExtensions.CurrentTimeZoneNow().AddYears(-1);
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
                if (array.Count <= 1)
                {
                    break;
                }
                historyDataSet.AddRange(array
                    .Where(w => Convert.ToDateTime(w[1]) != startDate)
                    .Select(s => (Convert.ToDateTime(s[1]), Convert.ToDouble(s[11]))));
                startDate = historyDataSet.Last().date;
            }

            historyDataSet.Add((onlineDate, onlinePrice));

            return historyDataSet;
        }

        private async Task<(double price, DateTime date)> GetPriceAndDateAsync(int addYears, string ticker, bool isHistory = false)
        {
            var loop = true;
            var value = string.Empty;
            var date = DateTimeExtensions.CurrentTimeZoneNow().AddYears(addYears);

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
            var i = value.Length - 1;
            while (value[i] == '0' && value[i - 1] != ',' && value[i - 1] != '.')
            {
                value = value.Remove(i, 1);
                --i;
            }

            return value.Replace(".", ",").Replace("-", "- ");
        }

        private static int GetMaxStringLength(IEnumerable<string> list)
        {
            return list.Select(str => str.Length).Concat(new[] { 0 }).Max();
        }
    }
}
