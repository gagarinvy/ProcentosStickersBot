using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using ProcentosStickersBot.Service.Extensions;
using ProcentosStickersBot.Settings;

namespace ProcentosStickersBot.Service
{
    public class ApiController : IDisposable
    {
        private readonly Dictionary<string, (HttpClient HttpClient, ApiSettings Settings)> _apiCatalog = 
            new Dictionary<string, (HttpClient httpClient, ApiSettings apiSettings)>();

        public ApiController(Dictionary<string, ApiSettings> apiSettings)
        {
            foreach (var (key, settings) in apiSettings)
            {
                var httpClient = new HttpClient
                {
                    DefaultRequestHeaders =
                    {
                        Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", 
                            Convert.ToBase64String(Encoding.ASCII.GetBytes($"{settings.Username}:{settings.Password}")))
                    }
                };

                _apiCatalog.Add(key, (httpClient, settings));
            }
        }

        public void Dispose()
        {
            foreach (var api in _apiCatalog)
            {
                api.Value.HttpClient.Dispose();
            }
        }

        public async Task<List<(DateTime Date, double Price)>> GetHistoryDataSetAsync(string apiKey, 
            string ticker, 
            DateTime startDate, 
            DateTime stopDate)
        {
            var historyDataSet = new List<(DateTime Date, double Price)>();

            while (startDate.Date < stopDate.Date)
            {
                var settings = _apiCatalog[apiKey].Settings;

                var uri = settings.HistoryData.Uri
                    .Replace("[ticker]", ticker)
                    .Replace("[from]", startDate.ToFormatString(settings.DateTimeFormat))
                    .Replace("[till]", stopDate.ToFormatString(settings.DateTimeFormat));

                var json = await DownloadDataAsync(apiKey, uri);
                var jObject = JObject.Parse(json);

                var prices = jObject.SelectTokens(settings.HistoryData.PriceJsonPath).Select(s => (double?)s).ToList();
                var dates = jObject.SelectTokens(settings.HistoryData.DateJsonPath).Select(s => s.ToDateTime(settings.DateTimeFormat)).ToList();

                if (!prices.Any() || !dates.Any())
                {
                    break;
                }

                historyDataSet.AddRange(dates
                    .Zip(prices)
                    .Where(w => w.First.HasValue && w.Second.HasValue)
                    .Select(s => (s.First.Value, s.Second.Value)));

                if (historyDataSet.Last().Date < stopDate)
                {
                    startDate = historyDataSet.Last().Date.AddDays(1);
                }
            }

            return historyDataSet;
        }

        public async Task<(double price, DateTime date)> GetPriceAndDateAsync(string apiKey, string ticker, DateTime now)
        {
            double? price;
            DateTime? date;

            do
            {
                var settings = _apiCatalog[apiKey].Settings;

                var uri = settings.CurrentData.Uri
                    .Replace("[ticker]", ticker)
                    .Replace("[from]", now.ToFormatString(settings.DateTimeFormat))
                    .Replace("[till]", now.ToFormatString(settings.DateTimeFormat));

                var json = await DownloadDataAsync(apiKey, uri);
                var jObject = JObject.Parse(json);

                price = (double?)jObject.SelectToken(settings.CurrentData.PriceJsonPath);
                date = jObject.SelectToken(settings.CurrentData.DateJsonPath).ToDateTime(settings.DateTimeFormat);

                if (price.HasValue && date.HasValue)
                {
                    break;
                }

                // When, for example, monday is weekend.
                now = now.AddDays(-1);

            } while (true);

            return (price.Value, date.Value);
        }

        private async Task<string> DownloadDataAsync(string apiKey, string uri)
        {
            var timeout = 10;
            string data;
            HttpStatusCode httpStatusCode;

            do
            {
                if (timeout-- == 0)
                {
                    throw new Exception($"{apiKey} stock market have not responded after 10 times...");
                }

                (httpStatusCode, data) = await GetDataAsync(apiKey, uri);
            } while (httpStatusCode != HttpStatusCode.OK);

            return data;
        }

        private async Task<(HttpStatusCode Code, string response)> GetDataAsync(string apiKey, string uri)
        {
            var data = string.Empty;
            var response = new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.BadGateway
            };
            try
            {
                response = await _apiCatalog[apiKey].HttpClient.GetAsync(uri);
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
    }
}
