# Bennit License Generator

Internal tool for generating signed license files compatible with the Bennit Worker Service license validator.

⚠️ **INTERNAL USE ONLY** - This tool is for vendor use only and should NEVER be distributed to customers.

## Prerequisites

- .NET 8.0 or later
- RSA key pair (2048 or 4096 bits)

## Setup

### Generate RSA Key Pair

```bash
# Generate private key (KEEP THIS SECURE - NEVER COMMIT!)
openssl genrsa -out private_key.pem 2048

# Extract public key (this goes to customers/Worker Service)
openssl rsa -in private_key.pem -pubout -out public_key.pem
```

### Build the Tool

```bash
cd tools/LicenseGenerator/Bennit.LicenseGenerator
dotnet build
```

## Usage

### Create a License

```bash
dotnet run -- create-license \
  --company "Acme Corp" \
  --edition Enterprise \
  --validFrom 2025-01-01 \
  --validTo 2026-01-01 \
  --maxNodes 5 \
  --features Metadata,QueryAnalysis,AIOptimization \
  --fingerprint ABC123 \
  --privateKey /path/to/private_key.pem \
  --output acme.lic
```

#### Options

| Option | Alias | Required | Description |
|--------|-------|----------|-------------|
| `--company` | `-c` | Yes | Company name for the license |
| `--edition` | `-e` | No | License edition: Community, Pro, Enterprise (default: Community) |
| `--validFrom` | `--from` | No | Start date (default: today) |
| `--validTo` | `--to` | No | End date (default: 1 year from today) |
| `--maxNodes` | `-n` | No | Maximum nodes allowed (default: 1) |
| `--features` | `-f` | No | Comma-separated feature list |
| `--fingerprint` | `--fp` | No | Environment fingerprint for binding |
| `--output` | `-o` | No | Output file path (default: license.lic) |
| `--privateKey` | `-k` | Yes | Path to RSA private key PEM file |
| `--licenseId` | `--id` | No | Specific license GUID (auto-generated if omitted) |

### Validate a License (Local Testing)

```bash
dotnet run -- validate-license \
  --license acme.lic \
  --publicKey /path/to/public_key.pem
```

#### Options

| Option | Alias | Required | Description |
|--------|-------|----------|-------------|
| `--license` | `-l` | Yes | Path to license file |
| `--publicKey` | `-k` | Yes | Path to RSA public key PEM file |

## License File Format

The generated license file is a JSON document with the following structure:

```json
{
  "LicenseId": "a1966c12-bafc-414d-8204-c98bfd0d1381",
  "CompanyName": "Acme Corp",
  "Edition": "Enterprise",
  "ValidFrom": "2025-01-01T00:00:00Z",
  "ValidTo": "2026-01-01T00:00:00Z",
  "MaxNodes": 5,
  "EnabledFeatures": [
    "Metadata",
    "QueryAnalysis",
    "AIOptimization"
  ],
  "EnvironmentFingerprint": "ABC123",
  "Signature": "Base64EncodedSignature..."
}
```

## Security Notes

1. **NEVER commit private keys to source control**
2. Store private keys in a secure location (e.g., HSM, secure vault)
3. The `.gitignore` file excludes `.pem` and `.key` files by default
4. This tool should not be included in production builds
5. The public key should be embedded in the Worker Service for validation

## Cryptography Details

- Algorithm: RSA with SHA-256
- Padding: PKCS#1
- Key Size: 2048 or 4096 bits recommended
- Signature: Base64-encoded

The signature is generated from a canonical JSON representation of the license payload (excluding the Signature field itself).
