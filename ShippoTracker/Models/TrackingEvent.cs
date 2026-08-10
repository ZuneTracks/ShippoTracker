namespace ShippoTracker.Models
{
    /// <summary>
    /// Represents a single tracking event in the shipment history.
    /// </summary>
    public class TrackingEvent
    {
        public string StatusDetail { get; set; }
        public string Location { get; set; }
        public string Timestamp { get; set; }
    }
}
