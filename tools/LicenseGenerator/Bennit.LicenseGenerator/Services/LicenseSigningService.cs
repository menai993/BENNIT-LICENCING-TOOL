using System.Security.Cryptography;
using System.Text;
using Bennit.LicenseGenerator.Models;

namespace Bennit.LicenseGenerator.Services;

/// <summary>
/// Service for signing and verifying license data using RSA cryptography.
/// </summary>
public sealed class LicenseSigningService : IDisposable
{
    private readonly RSA _rsa;
    private bool _disposed;

    private LicenseSigningService(RSA rsa)
    {
        _rsa = rsa;
    }

    /// <summary>
    /// Creates a signing service from a PEM-encoded private key file.
    /// </summary>
    /// <param name="privateKeyPath">Path to the PEM file containing the RSA private key.</param>
    /// <returns>A configured signing service.</returns>
    /// <exception cref="FileNotFoundException">Thrown when the key file is not found.</exception>
    /// <exception cref="CryptographicException">Thrown when the key is invalid.</exception>
    public static LicenseSigningService FromPrivateKeyFile(string privateKeyPath)
    {
        if (!File.Exists(privateKeyPath))
        {
            throw new FileNotFoundException($"Private key file not found: {privateKeyPath}");
        }

        var pemContent = File.ReadAllText(privateKeyPath);
        return FromPrivateKeyPem(pemContent);
    }

    /// <summary>
    /// Creates a signing service from a PEM-encoded private key string.
    /// </summary>
    /// <param name="pemContent">PEM-encoded RSA private key.</param>
    /// <returns>A configured signing service.</returns>
    /// <exception cref="CryptographicException">Thrown when the key is invalid.</exception>
    public static LicenseSigningService FromPrivateKeyPem(string pemContent)
    {
        var rsa = RSA.Create();
        rsa.ImportFromPem(pemContent.AsSpan());
        return new LicenseSigningService(rsa);
    }

    /// <summary>
    /// Creates a verification-only service from a PEM-encoded public key file.
    /// </summary>
    /// <param name="publicKeyPath">Path to the PEM file containing the RSA public key.</param>
    /// <returns>A configured signing service for verification only.</returns>
    /// <exception cref="FileNotFoundException">Thrown when the key file is not found.</exception>
    /// <exception cref="CryptographicException">Thrown when the key is invalid.</exception>
    public static LicenseSigningService FromPublicKeyFile(string publicKeyPath)
    {
        if (!File.Exists(publicKeyPath))
        {
            throw new FileNotFoundException($"Public key file not found: {publicKeyPath}");
        }

        var pemContent = File.ReadAllText(publicKeyPath);
        return FromPublicKeyPem(pemContent);
    }

    /// <summary>
    /// Creates a verification-only service from a PEM-encoded public key string.
    /// </summary>
    /// <param name="pemContent">PEM-encoded RSA public key.</param>
    /// <returns>A configured signing service for verification only.</returns>
    /// <exception cref="CryptographicException">Thrown when the key is invalid.</exception>
    public static LicenseSigningService FromPublicKeyPem(string pemContent)
    {
        var rsa = RSA.Create();
        rsa.ImportFromPem(pemContent.AsSpan());
        return new LicenseSigningService(rsa);
    }

    /// <summary>
    /// Signs the license data and sets the Signature property.
    /// </summary>
    /// <param name="licenseData">The license data to sign.</param>
    /// <exception cref="InvalidOperationException">Thrown if the private key is not loaded.</exception>
    public void SignLicense(LicenseData licenseData)
    {
        var payload = licenseData.ToCanonicalPayload();
        var payloadBytes = Encoding.UTF8.GetBytes(payload);

        try
        {
            var signatureBytes = _rsa.SignData(
                payloadBytes,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);

            licenseData.Signature = Convert.ToBase64String(signatureBytes);
        }
        catch (CryptographicException ex)
        {
            throw new InvalidOperationException(
                "Failed to sign license. Ensure a valid private key is loaded.", ex);
        }
    }

    /// <summary>
    /// Verifies the signature of a license.
    /// </summary>
    /// <param name="licenseData">The license data to verify.</param>
    /// <returns>True if the signature is valid, false otherwise.</returns>
    public bool VerifyLicense(LicenseData licenseData)
    {
        if (string.IsNullOrEmpty(licenseData.Signature))
        {
            return false;
        }

        try
        {
            var payload = licenseData.ToCanonicalPayload();
            var payloadBytes = Encoding.UTF8.GetBytes(payload);
            var signatureBytes = Convert.FromBase64String(licenseData.Signature);

            return _rsa.VerifyData(
                payloadBytes,
                signatureBytes,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Gets the RSA key size in bits.
    /// </summary>
    public int KeySize => _rsa.KeySize;

    public void Dispose()
    {
        if (!_disposed)
        {
            _rsa.Dispose();
            _disposed = true;
        }
    }
}
