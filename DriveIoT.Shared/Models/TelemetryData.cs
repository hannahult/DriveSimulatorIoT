using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DriveIoT.Shared.Models
{
    public class TelemetryData
    {
        public double Speed { get; set; }
        public double Rpm { get; set; }
        public double FuelLevel { get; set; }
        public double EngineTemp { get; set; }
        public string? ObdCode { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
