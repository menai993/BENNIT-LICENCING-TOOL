using System.CommandLine;
using Bennit.LicenseGenerator.Commands;

var rootCommand = new RootCommand("Bennit License Generator - Internal tool for generating signed license files")
{
    CreateLicenseCommand.Create(),
    ValidateLicenseCommand.Create()
};

return await rootCommand.InvokeAsync(args);
