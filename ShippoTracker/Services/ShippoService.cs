using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Windows.Data.Json;
using ShippoTracker.Models;

namespace ShippoTracker.Services
{
    /// <summary>
    /// Service responsible for communicating with the Shippo tracking API.
    /// Replace the placeholder API key with your actual key from https://goshippo.com
    /// </summary>
    public class ShippoService
    {
        private const string ApiBaseUrl = "https://api.goshippo.com/tracks/";
        private const string ApiKey = "shippo_test_6c13e2b364674eb955bbc2482c4f23f93bf81957";

        private static readonly HttpClient _httpClient = new HttpClient();

        public ShippoService()
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("ShippoToken", ApiKey);
            _httpClient.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
        }

        /// <summary>
        /// Retrieves tracking information from the Shippo API.
        /// </summary>
        /// <param name="carrier">Carrier slug (e.g. "fedex", "ups", "usps", "dhl")</param>
        /// <param name="trackingNumber">The tracking number to look up.</param>
        /// <returns>A populated <see cref="TrackingInfo"/> object, or null on failure.</returns>
        /// <exception cref="HttpRequestException">Thrown for network or HTTP errors.</exception>
        public async Task<TrackingInfo> GetTrackingInfoAsync(string carrier, string trackingNumber)
        {
            if (string.IsNullOrWhiteSpace(carrier))
                throw new ArgumentException("Carrier must not be empty.", nameof(carrier));

            if (string.IsNullOrWhiteSpace(trackingNumber))
                throw new ArgumentException("Tracking number must not be empty.", nameof(trackingNumber));

            string url = $"{ApiBaseUrl}{carrier}/{Uri.EscapeDataString(trackingNumber)}";

            HttpResponseMessage response = await _httpClient.GetAsync(new Uri(url)).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new HttpRequestException("API rate limit exceeded. Please try again in a few moments.");
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new HttpRequestException("Invalid API key. Please update your Shippo API key.");
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"Request failed with status: {(int)response.StatusCode} {response.ReasonPhrase}");
            }

            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return ParseTrackingResponse(json, trackingNumber, carrier);
        }

        private TrackingInfo ParseTrackingResponse(string json, string trackingNumber, string carrier)
        {
            JsonObject obj = JsonObject.Parse(json);

            string status = GetStringValue(obj, "tracking_status", "status") ?? "UNKNOWN";

            // Location
            JsonObject locationObj = GetNestedObject(obj, "tracking_status", "location");
            string location = FormatLocation(locationObj);

            // Last updated timestamp
            string updatedAt = GetStringValue(obj, "tracking_status", "object_updated")
                            ?? GetStringValue(obj, "tracking_status", "object_created")
                            ?? string.Empty;
            string lastUpdated = FormatTimestamp(updatedAt);

            // Estimated delivery
            string etaRaw = GetRootStringValue(obj, "eta") ?? string.Empty;
            string estimatedDelivery = string.IsNullOrEmpty(etaRaw) ? "N/A" : FormatTimestamp(etaRaw);

            // Tracking events
            var events = new List<TrackingEvent>();
            if (obj.ContainsKey("tracking_history"))
            {
                JsonArray trackingHistory = obj["tracking_history"].GetArray();
                foreach (IJsonValue eventValue in trackingHistory)
                {
                    if (eventValue.ValueType != JsonValueType.Object)
                        continue;

                    JsonObject eventObj = eventValue.GetObject();

                    string evtStatus = GetEventStatus(eventObj);
                    JsonObject evtLocation = eventObj.ContainsKey("location")
                        ? eventObj["location"].GetObject()
                        : null;
                    string evtTimestamp = FormatTimestamp(
                        GetRootStringValue(eventObj, "object_updated")
                        ?? GetRootStringValue(eventObj, "object_created")
                        ?? string.Empty);

                    events.Add(new TrackingEvent
                    {
                        StatusDetail = evtStatus,
                        Location = FormatLocation(evtLocation),
                        Timestamp = evtTimestamp
                    });
                }
            }

            return new TrackingInfo
            {
                TrackingNumber = trackingNumber,
                Carrier = carrier.ToUpperInvariant(),
                Status = status,
                CurrentLocation = string.IsNullOrEmpty(location) ? "Unknown" : location,
                LastUpdated = string.IsNullOrEmpty(lastUpdated) ? "N/A" : lastUpdated,
                EstimatedDelivery = estimatedDelivery,
                Events = events
            };
        }

        private string GetStringValue(JsonObject root, string key1, string key2)
        {
            if (!root.ContainsKey(key1)) return null;
            IJsonValue v1 = root[key1];
            if (v1.ValueType != JsonValueType.Object) return null;
            JsonObject inner = v1.GetObject();
            if (!inner.ContainsKey(key2)) return null;
            IJsonValue v2 = inner[key2];
            return v2.ValueType == JsonValueType.String ? v2.GetString() : null;
        }

        private string GetRootStringValue(JsonObject obj, string key)
        {
            if (!obj.ContainsKey(key)) return null;
            IJsonValue v = obj[key];
            return v.ValueType == JsonValueType.String ? v.GetString() : null;
        }

        private JsonObject GetNestedObject(JsonObject root, string key1, string key2)
        {
            if (!root.ContainsKey(key1)) return null;
            IJsonValue v1 = root[key1];
            if (v1.ValueType != JsonValueType.Object) return null;
            JsonObject inner = v1.GetObject();
            if (!inner.ContainsKey(key2)) return null;
            IJsonValue v2 = inner[key2];
            return v2.ValueType == JsonValueType.Object ? v2.GetObject() : null;
        }

        private string GetEventStatus(JsonObject eventObj)
        {
            string detail = GetRootStringValue(eventObj, "status_details");
            if (!string.IsNullOrEmpty(detail)) return detail;
            return GetRootStringValue(eventObj, "status") ?? string.Empty;
        }

        private string FormatLocation(JsonObject locationObj)
        {
            if (locationObj == null) return string.Empty;

            string city = GetRootStringValue(locationObj, "city") ?? string.Empty;
            string state = GetRootStringValue(locationObj, "state") ?? string.Empty;
            string country = GetRootStringValue(locationObj, "country") ?? string.Empty;

            var parts = new List<string>();
            if (!string.IsNullOrEmpty(city)) parts.Add(city);
            if (!string.IsNullOrEmpty(state)) parts.Add(state);
            if (!string.IsNullOrEmpty(country)) parts.Add(country);

            return string.Join(", ", parts);
        }

        private string FormatTimestamp(string rawTimestamp)
        {
            if (string.IsNullOrEmpty(rawTimestamp))
                return string.Empty;

            if (DateTimeOffset.TryParse(rawTimestamp, out DateTimeOffset dto))
            {
                return dto.LocalDateTime.ToString("MMM d, yyyy h:mm tt");
            }
            return rawTimestamp;
        }
    }
}
