using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using ProcentosStickersBot.Model;
using ProcentosStickersBot.Service.Extensions;
using ProcentosStickersBot.Settings;

namespace ProcentosStickersBot.Service
{
    public class CompanyController : IDisposable
    {
        private readonly CultureInfo _cultureInfo;
        private readonly Dictionary<string, (HttpClient HttpClient, ApiSettings ApiSettings)> _connectionInfo = new Dictionary<string, (HttpClient httpClient, ApiSettings apiSettings)>();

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

        public CompanyController(string cultureInfo, Dictionary<string, ApiSettings> connectionInfo)
        {
            foreach (var (key, connection) in connectionInfo)
            {
                var httpClient = new HttpClient
                {
                    DefaultRequestHeaders =
                    {
                        Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes($"{connection.Username}:{connection.Password}")))
                    }
                };
                _connectionInfo.Add(key, (httpClient, connection));  
            }

            _cultureInfo = CultureInfo.GetCultureInfo(cultureInfo);
        }

        public void Dispose()
        {
            foreach (var current in _connectionInfo)
            {
                current.Value.HttpClient.Dispose();
            }
        }

        public async Task<Company> FillCompanyAsync(string key, string ticker, DateTime date)
        {
            var (historyPrice, _) = await GetPriceAndDateAsync(key, ticker, date.AddYears(-1));
            var (onlinePrice, _) = await GetPriceAndDateAsync(key, ticker, date);
            var percentChangeForYear = (onlinePrice.Value - historyPrice.Value) / historyPrice.Value * 100.0;
            var historyDataSet = await GetHistoryDataSetAsync(key, ticker, date);

            var company =  new Company
            {
                CurrentPrice = DeleteZero(onlinePrice.Value.ToString("F3")),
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

            company.StickerSettings.ChartWidth = _chartSettings[maxLength].Width;
            company.StickerSettings.ChartTranslateByX = _chartSettings[maxLength].TranslateByX;

            return company;
        }

        public async Task<bool> IsTradingDayAsync(string key, string ticker, DateTime date)
        {
            var (onlinePrice, _) = await GetPriceAndDateAsync(key, ticker, date, true);

            return onlinePrice.HasValue;
        }

        private async Task<List<(DateTime Date, double Price)>> GetHistoryDataSetAsync(string key, string ticker, DateTime date)
        {
            var historyDataSet = new List<(DateTime date, double price)>();

            var (onlinePrice, onlineDate) = await GetPriceAndDateAsync(key, ticker, date);
            var stopDate = onlineDate.AddDays(-1);
            var startDate = DateTimeExtensions.Now().AddYears(-1);

            while (startDate.Date < stopDate.Date)
            {
                var uri = _connectionInfo[key].ApiSettings.HistoryDataUri
                    .Replace("[name]", ticker)
                    .Replace("[from]", startDate.ToString("yy-MM-dd"))
                    .Replace("[till]", stopDate.ToString("yy-MM-dd"));

                var json = await DownloadDataAsync(key, uri);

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

            historyDataSet.Add((onlineDate, onlinePrice.Value));

            return historyDataSet;
        }

        private async Task<(double? price, DateTime date)> GetPriceAndDateAsync(string key, string ticker, DateTime date, bool returnIfNotTradingDay = false)
        {
            var loop = true;
            double? value = null;

            while (loop)
            {
                var uri = _connectionInfo[key].ApiSettings.OnlineDataUri.Replace("[name]", ticker);

                if (uri.Contains("[from]") && uri.Contains("[till]"))
                {
                    uri = uri
                        .Replace("[from]", date.ToString("yy-MM-dd"))
                        .Replace("[till]", date.ToString("yy-MM-dd"));
                }

                var json = await DownloadDataAsync(key, uri);

                var data = JObject.Parse(json);

                value = (double?)data.SelectToken(_connectionInfo[key].ApiSettings.OnlineValuePath);

                // When, for example, monday is weekend
                if (!value.HasValue)
                {
                    if (returnIfNotTradingDay)
                    {
                        return (null, date);
                    }

                    date = date.AddDays(-1);

                    continue;
                }

                loop = false;
            }


            return (value, date);
        }

        private async Task<string> DownloadDataAsync(string key, string uri)
        {
            var timeout = 10;
            var (httpStatusCode, data) = await GetDataAsync(key, uri);

            while (httpStatusCode != HttpStatusCode.OK)
            {
                (httpStatusCode, data) = await GetDataAsync(key, uri);
                if (timeout-- == 0)
                {
                    throw new Exception($"{key} stock market have not responded after 10 times...");
                }
            }

            return data;
        }

        private async Task<(HttpStatusCode Code, string response)> GetDataAsync(string key, string uri)
        {
            var data = string.Empty;
            var response = new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.BadGateway
            };
            try
            {
                response = await _connectionInfo[key].HttpClient.GetAsync(uri);
            }
            catch
            {
                // Ignored.
            }

            if (response.StatusCode == HttpStatusCode.OK)
            {
                data = await response.Content.ReadAsStringAsync();
            }

            return (response.StatusCode, data);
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
