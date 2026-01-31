using System.CommandLine;
using Bennit.LicenseGenerator.Services;

namespace Bennit.LicenseGenerator.Commands;

/// <summary>
/// Command handler for validating licenses locally.
/// </summary>
public static class ValidateLicenseCommand
{
    /// <summary>
    /// Creates the validate-license command with all options.
    /// </summary>
    public static Command Create()
    {
        var licenseFileOption = new Option<string>(
            aliases: new[] { "--license", "-l" },
            description: "Path to the license file to validate")
        { IsRequired = true };

        var publicKeyOption = new Option<string>(
            aliases: new[] { "--publicKey", "-k" },
            description: "Path to the RSA public key PEM file")
        { IsRequired = true };

        var command = new Command("validate-license", "Validate an existing license file")
        {
            licenseFileOption,
            publicKeyOption
        };

        command.SetHandler(async (context) =>
        {
            var licenseFile = context.ParseResult.GetValueForOption(licenseFileOption)!;
            var publicKeyPath = context.ParseResult.GetValueForOption(publicKeyOption)!;

            try
            {
                await ExecuteAsync(licenseFile, publicKeyPath);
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

    private static Task ExecuteAsync(string licenseFile, string publicKeyPath)
    {
        Console.WriteLine($"Loading license from: {licenseFile}");
        var licenseData = LicenseFileService.LoadLicense(licenseFile);

        Console.WriteLine();
        Console.WriteLine("License Details:");
        Console.WriteLine($"  License ID:   {licenseData.LicenseId}");
        Console.WriteLine($"  Company:      {licenseData.CompanyName}");
        Console.WriteLine($"  Edition:      {licenseData.Edition}");
        Console.WriteLine($"  Valid From:   {licenseData.ValidFrom:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine($"  Valid To:     {licenseData.ValidTo:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine($"  Max Nodes:    {licenseData.MaxNodes}");
        Console.WriteLine($"  Features:     {(licenseData.EnabledFeatures.Count > 0 ? string.Join(", ", licenseData.EnabledFeatures) : "(none)")}");
        Console.WriteLine($"  Fingerprint:  {(string.IsNullOrEmpty(licenseData.EnvironmentFingerprint) ? "(none)" : licenseData.EnvironmentFingerprint)}");

        Console.WriteLine();
        Console.WriteLine($"Loading public key from: {publicKeyPath}");

        using var signingService = LicenseSigningService.FromPublicKeyFile(publicKeyPath);
        Console.WriteLine($"  Key size: {signingService.KeySize} bits");

        Console.WriteLine();
        Console.WriteLine("Validating signature...");
        var isValid = signingService.VerifyLicense(licenseData);

        Console.WriteLine();
        if (isValid)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✓ License signature is VALID");
            Console.ResetColor();

            // Check validity period
            var now = DateTime.UtcNow;
            if (now < licenseData.ValidFrom)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"⚠ License is not yet valid (starts {licenseData.ValidFrom:yyyy-MM-dd})");
                Console.ResetColor();
            }
            else if (now > licenseData.ValidTo)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"⚠ License has expired (ended {licenseData.ValidTo:yyyy-MM-dd})");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("✓ License is currently active");
                Console.ResetColor();
            }
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("✗ License signature is INVALID");
            Console.ResetColor();
            throw new InvalidOperationException("License validation failed: Invalid signature");
        }

        return Task.CompletedTask;
    }
}
