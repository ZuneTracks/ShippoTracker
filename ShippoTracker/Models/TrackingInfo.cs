using System.Collections.Generic;

namespace ShippoTracker.Models
{
    /// <summary>
    /// Represents the full tracking information for a package.
    /// </summary>
    public class TrackingInfo
    {
        public string TrackingNumber { get; set; }
        public string Carrier { get; set; }
        public string Status { get; set; }
        public string CurrentLocation { get; set; }
        public string LastUpdated { get; set; }
        public string EstimatedDelivery { get; set; }
        public List<TrackingEvent> Events { get; set; } = new List<TrackingEvent>();
    }
}
