using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bennit.LicenseGenerator.Models;

/// <summary>
/// License data model matching the Worker Service LicenseData format.
/// </summary>
public sealed class LicenseData
{
    /// <summary>
    /// Unique identifier for the license.
    /// </summary>
    [JsonPropertyOrder(0)]
    public Guid LicenseId { get; set; }

    /// <summary>
    /// Company name the license is issued to.
    /// </summary>
    [JsonPropertyOrder(1)]
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>
    /// License edition (Community, Pro, Enterprise).
    /// </summary>
    [JsonPropertyOrder(2)]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public LicenseEdition Edition { get; set; }

    /// <summary>
    /// License validity start date (UTC).
    /// </summary>
    [JsonPropertyOrder(3)]
    public DateTime ValidFrom { get; set; }

    /// <summary>
    /// License validity end date (UTC).
    /// </summary>
    [JsonPropertyOrder(4)]
    public DateTime ValidTo { get; set; }

    /// <summary>
    /// Maximum number of nodes allowed.
    /// </summary>
    [JsonPropertyOrder(5)]
    public int MaxNodes { get; set; }

    /// <summary>
    /// List of enabled features.
    /// </summary>
    [JsonPropertyOrder(6)]
    public List<string> EnabledFeatures { get; set; } = new();

    /// <summary>
    /// Environment fingerprint for binding the license.
    /// </summary>
    [JsonPropertyOrder(7)]
    public string EnvironmentFingerprint { get; set; } = string.Empty;

    /// <summary>
    /// Base64-encoded digital signature.
    /// Generated after all other fields are set.
    /// </summary>
    [JsonPropertyOrder(8)]
    public string Signature { get; set; } = string.Empty;

    /// <summary>
    /// Creates a canonical JSON representation of the license payload (excluding signature).
    /// Used for signing and verification.
    /// </summary>
    public string ToCanonicalPayload()
    {
        var payload = new
        {
            LicenseId,
            CompanyName,
            Edition = Edition.ToString(),
            ValidFrom = ValidFrom.ToString("O"),
            ValidTo = ValidTo.ToString("O"),
            MaxNodes,
            EnabledFeatures,
            EnvironmentFingerprint
        };

        return JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = null
        });
    }

    /// <summary>
    /// Serializes the complete license data to JSON.
    /// </summary>
    public string ToJson(bool indented = true)
    {
        return JsonSerializer.Serialize(this, new JsonSerializerOptions
        {
            WriteIndented = indented,
            PropertyNamingPolicy = null
        });
    }

    /// <summary>
    /// Deserializes license data from JSON.
    /// </summary>
    public static LicenseData? FromJson(string json)
    {
        return JsonSerializer.Deserialize<LicenseData>(json, new JsonSerializerOptions
        {
            PropertyNamingPolicy = null
        });
    }
}
