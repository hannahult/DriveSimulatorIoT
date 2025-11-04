using DriveIoT.Shared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace DriveIoT.Simulator
{
    internal class Car
    {
        private const double MaxFuelConsumptionPerSecond = 0.005; // liters per second
        private const int IdleRpm = 800;
        private const int MaxRpm = 6000;
        private const int MinSpeed = 0;
        private const int MaxSpeed = 120; // km/h
        private const int UpdateIntervalSeconds = 15;
        private const int TripDurationMinutes = 10;

        // Instance variables to track the car's state
        private double _currentSpeed = 0;
        private double _currentRpm = IdleRpm;
        private double _currentFuelLevel = 100.0; // Starts at 100%
        private readonly Random _random = new Random();
        private double _latitude = 59.3293;
        private double _longitude = 18.0686;

        private readonly HttpClient _httpClient = new HttpClient();
        private readonly string _thingSpeakWriteKey = Environment.GetEnvironmentVariable("THINGSPEAK_WRITE_KEY");;
        private readonly string _thingSpeakUrl = "https://api.thingspeak.com/update";

        // Retry mechanism
        private readonly Queue<TelemetryData> _retryQueue = new();
        private const int MaxRetryAttempts = 3;
        private const int RetryDelaySeconds = 5;

        // OBD-Codes
        private readonly List<(string Code, string Description)> _obdCodes = new()
        {
            ("P0300", "Random/Multiple Cylinder Misfire Detected"),
            ("P0420", "Catalyst System Efficiency Below Threshold"),
            ("P0171", "System Too Lean (Bank 1)"),
            ("P0113", "Intake Air Temperature Sensor High Input"),
            ("P0128", "Coolant Thermostat Below Regulating Temperature")
        };

        // Main simulation loop
        public async Task StartSimulation()
        {
            Console.WriteLine("Starting car telemetry simulation...");
            var startTime = DateTime.Now;

            while (true)
            {
                var elapsedTime = DateTime.Now - startTime;
                if (elapsedTime.TotalMinutes >= TripDurationMinutes)
                {
                    Console.WriteLine("Simulation finished. Trip duration reached.");
                    break;
                }

                SimulateTrip();
                UpdateGpsCoordinates(_currentSpeed, UpdateIntervalSeconds);

                var data = new TelemetryData
                {
                    Speed = Math.Round(_currentSpeed, 2),
                    Rpm = Math.Round(_currentRpm, 2),
                    FuelLevel = Math.Round(_currentFuelLevel, 2),
                    EngineTemp = Math.Round(GenerateEngineTemperature(), 2),
                    ObdCode = GenerateObdCode(),
                    Latitude = Math.Round(_latitude, 6),
                    Longitude = Math.Round(_longitude, 6),
                };

                Console.WriteLine($"Time: {elapsedTime.TotalSeconds:F0}s | Speed: {_currentSpeed:F0} km/h | RPM: {_currentRpm:F0} | Fuel: {_currentFuelLevel:F1}% | Position: {Math.Round(_latitude, 6)},{Math.Round(_longitude, 6)}");

                // Send data to ThingSpeak
                await SendDataToThingSpeak(data);

                // Process any queued data
                await ProcessRetryQueueAsync();

                Thread.Sleep(TimeSpan.FromSeconds(UpdateIntervalSeconds));
            }
        }

        // Simulates the car's movement and state changes
        private void SimulateTrip()
        {
            // Simple state machine for the trip: Idle -> Accelerate -> Cruise -> Decelerate -> Idle
            string tripPhase;
            if (_currentSpeed < 30)
            {
                tripPhase = "Accelerating";
            }
            else if (_currentSpeed < 90)
            {
                tripPhase = "Cruising";
            }
            else
            {
                tripPhase = "Decelerating";
            }

            // Adjust speed and RPM based on the current phase
            switch (tripPhase)
            {
                case "Accelerating":
                    _currentSpeed += _random.Next(2, 5); // Increase speed
                    _currentRpm = CalculateRpm(_currentSpeed);
                    break;
                case "Cruising":
                    _currentSpeed += _random.NextDouble() * 2 - 1; // Slight random fluctuation
                    _currentRpm = CalculateRpm(_currentSpeed);
                    break;
                case "Decelerating":
                    _currentSpeed -= _random.Next(2, 5); // Decrease speed
                    _currentRpm = CalculateRpm(_currentSpeed);
                    break;
            }

            // Clamp speed to a realistic range
            _currentSpeed = Math.Max(MinSpeed, Math.Min(MaxSpeed, _currentSpeed));
            _currentRpm = Math.Max(IdleRpm, _currentRpm);

            // Calculate fuel consumption based on speed and RPM
            double consumptionRate = (_currentSpeed / MaxSpeed) * (_currentRpm / MaxRpm) * MaxFuelConsumptionPerSecond;
            _currentFuelLevel -= consumptionRate * UpdateIntervalSeconds;
            _currentFuelLevel = Math.Max(0, _currentFuelLevel);
        }

        // A simple function to calculate RPM based on speed for a more realistic feel
        private double CalculateRpm(double speed)
        {
            if (speed < 1)
            {
                return IdleRpm;
            }
            // A simple linear relationship for simulation purposes
            return IdleRpm + (speed / MaxSpeed) * (MaxRpm - IdleRpm);
        }

        // Generates a realistic engine temperature based on speed
        private double GenerateEngineTemperature()
        {
            // Engine runs hotter at higher RPM/speed
            double baseTemp = 85;
            double speedFactor = _currentSpeed / MaxSpeed;
            double temp = baseTemp + (speedFactor * _random.Next(0, 15));
            return Math.Max(80, Math.Min(110, temp));
        }

        // Sends telemetry data to ThingSpeak
        private async Task SendDataToThingSpeak(TelemetryData data, int attempt = 1)
        {
            var queryString = $"?api_key={_thingSpeakWriteKey}" +
                              $"&field1={data.Speed}" +
                              $"&field2={data.Rpm}" +
                              $"&field3={data.FuelLevel}" +
                              $"&field4={data.EngineTemp}" +
                              (data.ObdCode !=null ? $"&field5={data.ObdCode}" : "") + //Adding ObdCode if it exists
                              $"&field6={data.Latitude}" +
                              $"&field7={data.Longitude}";

            try
            {
                var response = await _httpClient.GetAsync($"{_thingSpeakUrl}{queryString}");
                if (!response.IsSuccessStatusCode)
                {
                    throw new HttpRequestException($"Upload failed: {response.StatusCode}");
                }

                Console.WriteLine("Data sent to ThingSpeak!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending data: {ex.Message}");

                if (attempt < MaxRetryAttempts)
                {
                    Console.WriteLine($"Retrying in {RetryDelaySeconds} seconds... (Attempt {attempt + 1})");
                    await Task.Delay(TimeSpan.FromSeconds(RetryDelaySeconds));
                    await SendDataToThingSpeak(data, attempt + 1);
                }
                else
                {
                    Console.WriteLine("Max retry attempts reached. Adding to local queue.");
                    _retryQueue.Enqueue(data);
                }
            }
        }

        // Processes the retry queue to resend failed data
        private async Task ProcessRetryQueueAsync()
        {
            while (_retryQueue.Count > 0)
            {
                var item = _retryQueue.Dequeue();
                await SendDataToThingSpeak(item);
            }
        }

        // Randomly generates an OBD error code with a certain probability
        private string? GenerateObdCode()
        {
            // 10% chance of create error code
            if (_random.Next(0, 10) == 0)
            {
                var randomCode = _obdCodes[_random.Next(_obdCodes.Count)];
                Console.WriteLine($"Error code genereted: {randomCode.Code} - {randomCode.Description}");
                return randomCode.Code;
            }
            return null;
        }

        // Update coordinates based on speed and random direction changes
        private void UpdateGpsCoordinates(double speedKmh, int intervalSeconds)
        {
            // Calculate distance
            double speedMs = _currentSpeed / 3.6;
            double distance = speedMs * intervalSeconds;

            // Caltulatce circa degrees, 1 degrees = ca 111000m
            double deltaDegrees = distance / 111000.0;

            // Tweak direction of car
            double directionLat = (_random.NextDouble() - 0.5) * 0.5;
            double directionLon = (_random.NextDouble() - 0.5) * 0.5;

            // Move car proportionally of speed
            _latitude += deltaDegrees * (1 + directionLat);
            _longitude += deltaDegrees * (1 + directionLon);
        }
    }
}
