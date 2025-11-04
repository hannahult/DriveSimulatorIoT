
using DriveIoT.Shared.Models;
using DotNetEnv;

namespace DriveIoT.Analytics
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Env.Load();

            Console.WriteLine("DriveIoT Analytics");
            var channelId = "3124431";
            var client = new ThingSpeakClient(channelId!);

            Console.WriteLine("[1]Get latest 24 ours of data");
            Console.WriteLine("[2]Get latest 100 data points");
            Console.WriteLine("Select an option: ");
            var option = Console.ReadKey();

            var data = new List<TelemetryData>();

            switch (option.KeyChar)
            {
                case '1':
                    data = await client.GetLatestDataAsync(); // Fetch 24 hours data
                    break;
                case '2':
                    data = await client.GetDataLast24HoursAsync(); // Fetch 100 data points
                    break;
                default:
                    Console.WriteLine("\nInvalid option. Exiting.");
                    return;
            }

            if (data.Count == 0)
            {
                Console.WriteLine("No telemetry data retrieved.");
                return;
            }

            // Basic Analytics
            Console.WriteLine($"\nNumber of data points: {data.Count}");
            var avgSpeed = data.Average(d => d.Speed);
            var avgRpm = data.Average(d => d.Rpm);
            var avgFuel = data.Average(d => d.FuelLevel);
            var avgTemp = data.Average(d => d.EngineTemp);

            Console.WriteLine($"Average Speed: {avgSpeed:F2} km/h");
            Console.WriteLine($"Average RPM: {avgRpm:F2}");
            Console.WriteLine($"Average Fuel Level: {avgFuel:F2} %");
            Console.WriteLine($"Average Engine Temperature: {avgTemp:F2} °C");

            var maxSpeed = data.Max(d => d.Speed);
            var maxTemp = data.Max(d => d.EngineTemp);

            Console.WriteLine($"Max Speed: {maxSpeed:F2} km/h");
            Console.WriteLine($"Max Engine Temperature: {maxTemp:F2} °C");

            // OBD Error Codes Analysis
            var errorCodes = data
                             .Where(d => !string.IsNullOrEmpty(d.ObdCode))
                             .Select(d => d.ObdCode)
                             .Distinct()
                             .ToList();

            if (errorCodes.Any())
            {
                Console.WriteLine("OBD Error Codes encountered:");
                foreach (var code in errorCodes)
                {
                    Console.WriteLine($"- {code}");

                }
            }
            else
            {
                Console.WriteLine("No OBD Error Codes encountered.");
            }

            // GPS coordinates
            var start = data.First();
            var last = data.Last();
            Console.WriteLine($"\nStart position for car {start.Latitude:F6}, {start.Longitude:F6}");
            Console.WriteLine($"\nLast position for car {last.Latitude:F6}, {last.Longitude:F6}");

        }
    }
}
