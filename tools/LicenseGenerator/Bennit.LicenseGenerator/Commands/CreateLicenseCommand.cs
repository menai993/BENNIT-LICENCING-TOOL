using System.CommandLine;
using Bennit.LicenseGenerator.Models;
using Bennit.LicenseGenerator.Services;

namespace Bennit.LicenseGenerator.Commands;

/// <summary>
/// Command handler for creating licenses.
/// </summary>
public static class CreateLicenseCommand
{
    /// <summary>
    /// Creates the create-license command with all options.
    /// </summary>
    public static Command Create()
    {
        var companyOption = new Option<string>(
            aliases: new[] { "--company", "-c" },
            description: "Company name for the license")
        { IsRequired = true };

        var editionOption = new Option<LicenseEdition>(
            aliases: new[] { "--edition", "-e" },
            description: "License edition (Community, Pro, Enterprise)",
            getDefaultValue: () => LicenseEdition.Community);

        var validFromOption = new Option<DateTime>(
            aliases: new[] { "--validFrom", "--from" },
            description: "License validity start date (UTC, format: yyyy-MM-dd)",
            getDefaultValue: () => DateTime.UtcNow.Date);

        var validToOption = new Option<DateTime>(
            aliases: new[] { "--validTo", "--to" },
            description: "License validity end date (UTC, format: yyyy-MM-dd)",
            getDefaultValue: () => DateTime.UtcNow.Date.AddYears(1));

        var maxNodesOption = new Option<int>(
            aliases: new[] { "--maxNodes", "-n" },
            description: "Maximum number of nodes allowed",
            getDefaultValue: () => 1);

        var featuresOption = new Option<string>(
            aliases: new[] { "--features", "-f" },
            description: "Comma-separated list of enabled features",
            getDefaultValue: () => string.Empty);

        var fingerprintOption = new Option<string>(
            aliases: new[] { "--fingerprint", "--fp" },
            description: "Environment fingerprint for license binding",
            getDefaultValue: () => string.Empty);

        var outputOption = new Option<string>(
            aliases: new[] { "--output", "-o" },
            description: "Output file path for the license",
            getDefaultValue: () => "license.lic");

        var privateKeyOption = new Option<string>(
            aliases: new[] { "--privateKey", "-k" },
            description: "Path to the RSA private key PEM file")
        { IsRequired = true };

        var licenseIdOption = new Option<Guid?>(
            aliases: new[] { "--licenseId", "--id" },
            description: "Specific license ID (optional, generated if not provided)");

        var command = new Command("create-license", "Create a new signed license file")
        {
            companyOption,
            editionOption,
            validFromOption,
            validToOption,
            maxNodesOption,
            featuresOption,
            fingerprintOption,
            outputOption,
            privateKeyOption,
            licenseIdOption
        };

        command.SetHandler(async (context) =>
        {
            var company = context.ParseResult.GetValueForOption(companyOption)!;
            var edition = context.ParseResult.GetValueForOption(editionOption);
            var validFrom = context.ParseResult.GetValueForOption(validFromOption);
            var validTo = context.ParseResult.GetValueForOption(validToOption);
            var maxNodes = context.ParseResult.GetValueForOption(maxNodesOption);
            var featuresString = context.ParseResult.GetValueForOption(featuresOption);
            var fingerprint = context.ParseResult.GetValueForOption(fingerprintOption);
            var output = context.ParseResult.GetValueForOption(outputOption)!;
            var privateKeyPath = context.ParseResult.GetValueForOption(privateKeyOption)!;
            var licenseId = context.ParseResult.GetValueForOption(licenseIdOption);

            try
            {
                await ExecuteAsync(
                    company,
                    edition,
                    validFrom,
                    validTo,
                    maxNodes,
                    featuresString ?? string.Empty,
                    fingerprint ?? string.Empty,
                    output,
                    privateKeyPath,
                    licenseId);

                context.ExitCode = 0;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Error.WriteLine($"Error: {ex.Message}");
                Console.ResetColor();
                context.ExitCode = 1;
            }
        });

        return command;
    }

    private static Task ExecuteAsync(
        string company,
        LicenseEdition edition,
        DateTime validFrom,
        DateTime validTo,
        int maxNodes,
        string featuresString,
        string fingerprint,
        string output,
        string privateKeyPath,
        Guid? licenseId)
    {
        // Validate dates
        if (validTo <= validFrom)
        {
            throw new ArgumentException("ValidTo date must be after ValidFrom date.");
        }

        // Validate max nodes
        if (maxNodes < 1)
        {
            throw new ArgumentException("MaxNodes must be at least 1.");
        }

        // Parse features
        var features = string.IsNullOrWhiteSpace(featuresString)
            ? new List<string>()
            : featuresString.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        // Create license data
        var licenseData = new LicenseData
        {
            LicenseId = licenseId ?? Guid.NewGuid(),
            CompanyName = company,
            Edition = edition,
            ValidFrom = DateTime.SpecifyKind(validFrom, DateTimeKind.Utc),
            ValidTo = DateTime.SpecifyKind(validTo, DateTimeKind.Utc),
            MaxNodes = maxNodes,
            EnabledFeatures = features,
            EnvironmentFingerprint = fingerprint
        };

        Console.WriteLine("Creating license...");
        Console.WriteLine($"  License ID:   {licenseData.LicenseId}");
        Console.WriteLine($"  Company:      {licenseData.CompanyName}");
        Console.WriteLine($"  Edition:      {licenseData.Edition}");
        Console.WriteLine($"  Valid From:   {licenseData.ValidFrom:yyyy-MM-dd}");
        Console.WriteLine($"  Valid To:     {licenseData.ValidTo:yyyy-MM-dd}");
        Console.WriteLine($"  Max Nodes:    {licenseData.MaxNodes}");
        Console.WriteLine($"  Features:     {(features.Count > 0 ? string.Join(", ", features) : "(none)")}");
        Console.WriteLine($"  Fingerprint:  {(string.IsNullOrEmpty(fingerprint) ? "(none)" : fingerprint)}");

        // Load private key and sign
        Console.WriteLine();
        Console.WriteLine($"Loading private key from: {privateKeyPath}");

        using var signingService = LicenseSigningService.FromPrivateKeyFile(privateKeyPath);
        Console.WriteLine($"  Key size: {signingService.KeySize} bits");

        Console.WriteLine("Signing license...");
        signingService.SignLicense(licenseData);
        Console.WriteLine("  Signature generated successfully.");

        // Save license file
        Console.WriteLine();
        Console.WriteLine($"Saving license to: {output}");
        LicenseFileService.SaveLicense(licenseData, output);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine();
        Console.WriteLine("License created successfully!");
        Console.ResetColor();

        return Task.CompletedTask;
    }
}
