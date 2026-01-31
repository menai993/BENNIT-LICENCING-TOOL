using Bennit.LicenseGenerator.Models;

namespace Bennit.LicenseGenerator.Services;

/// <summary>
/// Service for reading and writing license files.
/// </summary>
public static class LicenseFileService
{
    /// <summary>
    /// Saves license data to a file.
    /// </summary>
    /// <param name="licenseData">The license data to save.</param>
    /// <param name="outputPath">The output file path.</param>
    /// <param name="indented">Whether to use indented JSON formatting.</param>
    public static void SaveLicense(LicenseData licenseData, string outputPath, bool indented = true)
    {
        var json = licenseData.ToJson(indented);
        var directory = Path.GetDirectoryName(outputPath);
        
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(outputPath, json);
    }

    /// <summary>
    /// Loads license data from a file.
    /// </summary>
    /// <param name="inputPath">The input file path.</param>
    /// <returns>The loaded license data.</returns>
    /// <exception cref="FileNotFoundException">Thrown when the file is not found.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the file cannot be parsed.</exception>
    public static LicenseData LoadLicense(string inputPath)
    {
        if (!File.Exists(inputPath))
        {
            throw new FileNotFoundException($"License file not found: {inputPath}");
        }

        var json = File.ReadAllText(inputPath);
        var licenseData = LicenseData.FromJson(json);

        if (licenseData == null)
        {
            throw new InvalidOperationException($"Failed to parse license file: {inputPath}");
        }

        return licenseData;
    }
}
