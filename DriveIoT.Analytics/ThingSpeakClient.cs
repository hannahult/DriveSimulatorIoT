using DriveIoT.Shared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DriveIoT.Analytics
{
    internal class ThingSpeakClient
    {
        private readonly string _channelId;
        private readonly HttpClient _httpClient = new();
        private readonly string _thingSpeakReadKey = Environment.GetEnvironmentVariable("THINGSPEAK_READ_KEY");


        public ThingSpeakClient(string channelId)
        {
            _channelId = channelId;
        }

        public async Task<List<TelemetryData>> GetLatestDataAsync()
        {
            try
            {
                string url = $"https://api.thingspeak.com/channels/{_channelId}/feeds.json?api_key={_thingSpeakReadKey}&results=100";
                return await FetchDataAsync(url);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching data: {ex.Message}");
                return new List<TelemetryData>();
            }
        }
        public async Task<List<TelemetryData>> GetDataLast24HoursAsync()
        {
            try
            {
                var startTime = DateTime.UtcNow.AddHours(-24).ToString("yyyy-MM-ddTHH:mm:ssZ");
                string url = $"https://api.thingspeak.com/channels/{_channelId}/feeds.json?api_key={_thingSpeakReadKey}&start={startTime}";
                return await FetchDataAsync(url);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching 24 hours data: {ex.Message}");
                return new List<TelemetryData>();
            }
        }
        private async Task<List<TelemetryData>> FetchDataAsync(string url)
        {
            var dataList = new List<TelemetryData>();

            try
            {
                var json = await _httpClient.GetStringAsync(url);
                var document = JsonDocument.Parse(json);
                var feeds = document.RootElement.GetProperty("feeds");

                foreach (var feed in feeds.EnumerateArray())
                {
                    if (double.TryParse(feed.GetProperty("field1").GetString(), out double speed) &&
                        double.TryParse(feed.GetProperty("field2").GetString(), out double rpm) &&
                        double.TryParse(feed.GetProperty("field3").GetString(), out double fuel) &&
                        double.TryParse(feed.GetProperty("field4").GetString(), out double temp) &&
                        double.TryParse(feed.GetProperty("field6").GetString(), out double lat) &&
                        double.TryParse(feed.GetProperty("field7").GetString(), out double lon))
                    {
                        string? obdCode = feed.GetProperty("field5").GetString();

                        dataList.Add(new TelemetryData
                        {
                            Speed = speed,
                            Rpm = rpm,
                            FuelLevel = fuel,
                            EngineTemp = temp,
                            ObdCode = string.IsNullOrEmpty(obdCode) ? null : obdCode,
                            Latitude = lat,
                            Longitude = lon,
                            Timestamp = DateTime.Parse(feed.GetProperty("created_at").GetString()!)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching data: {ex.Message}");
            }
            return dataList;
        }
    }
}
