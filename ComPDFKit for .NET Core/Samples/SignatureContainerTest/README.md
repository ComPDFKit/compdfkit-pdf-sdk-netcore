# Complete external CMS container signature

This C# 7.3 / .NET 8 console sample demonstrates
`CPDFExternalSignatureSigner.SignWithContainer(document, sourcePath, outputPath, options, provider)`.
The document is opened from exactly `sourcePath`, released in `finally`, and the
published output is independently reopened and validated after signing.

The provider receives the **32-byte SHA-256 digest of the PDF ByteRange** and must
return a **complete detached DER CMS/PKCS#7 SignedData container**, including the
signer's certificate. It must not return a raw RSA signature, Base64, PEM, JSON,
or a CMS signature over the digest treated as fresh document content. The digest
must not be hashed a second time as though it were the original PDF.

## SDK prerequisite and build

The original SDK package's `Lib` assemblies predate the new external-container
signature and validation APIs. Building against those original assemblies will
fail; use matching updated managed and native SDK builds. Do not replace the
package's DLLs. From the `Samples` directory, set the MSBuild override properties
instead (replace these illustrative paths with your build outputs):

```powershell
dotnet build .\SignatureContainerTest\CS\SignatureContainerTest.csproj -c Release "-p:ComPDFKitManagedAssembly=C:\sdk-build\managed\ComPDFKit.NET.dll" "-p:ComPDFKitNativeDirectory=C:\sdk-build\native"
```

`ComPDFKitManagedAssembly` is the full path to `ComPDFKit.NET.dll`;
`ComPDFKitNativeDirectory` is the directory containing the matching native library.
The common project configuration copies that native library into the sample's
build output; it does not overwrite the SDK package's `Lib` directory. Managed,
native and process architectures must match. A license with signature support is
required. The default license and `CommonFivePage.pdf` are copied from the Samples
resources; `--license` and `--pdf` override them.

All run commands below use the build just created (`--no-build`). If you rebuild
with `dotnet run`, pass both override properties again.

## Local mode: default, no service

```powershell
dotnet run --project .\SignatureContainerTest\CS\SignatureContainerTest.csproj -c Release --no-build -- --out .\Output\ContainerLocal
```

With no arguments the mode is `local`. The shared sample helper creates a local
test PKCS#12 identity and a PEM trust certificate under the output directory.
The callback builds a complete detached CMS container in .NET using the loaded
RSA key. The identity is obtained **before** the signing call; the callback does
not invoke SDK APIs while native signing is in progress.

The generated self-signed identity and its explicit demo trust anchor are only
for offline demonstration. They are not trusted by the OS, Acrobat or a public
CA. The private key is available to this process: **this is not a production HSM
example**. Do not use the generated identity to sign real documents. Existing
sample identity files are reused, not silently overwritten.

To use your own RSA PKCS#12 identity and explicitly configured trust roots:

```powershell
# Provision COMPDFKIT_P12_PASSWORD securely in the environment first.
dotnet run --project .\SignatureContainerTest\CS\SignatureContainerTest.csproj -c Release --no-build -- --mode local --p12 C:\certs\signer.p12 --trust C:\certs\roots.pem --pdf C:\docs\input.pdf --out .\Output\ContainerOwnIdentity
```

`--p12-password` is also supported, but an environment secret avoids putting it
in shell history. No passwords or bearer tokens are printed by this sample.
An externally supplied signing identity is not automatically a trust anchor.

## HTTP mode: explicit opt-in

The sample never starts a service or executes the Java package's service scripts.
Only an explicit `--mode http --endpoint ...` enables HTTP signing. Configure and
operate a trusted external service separately. For example:

```powershell
# Optional: provision SAMPLE_CONTAINER_BEARER_TOKEN securely in the environment.
dotnet run --project .\SignatureContainerTest\CS\SignatureContainerTest.csproj -c Release --no-build -- --mode http --endpoint https://your-signing-service.example/cms --trust C:\certs\service-roots.pem --pdf C:\docs\input.pdf --out .\Output\ContainerHttp
```

The endpoint above is a placeholder, not a bundled or public signing service.
HTTP mode does not initialize the local demo PKCS#12 identity or reuse its random
demo root to trust the service's certificate. Without `--trust`, the sample warns
that service certificate trust is not established, even if document integrity
passes. Use independently verified trust anchors; never trust an arbitrary root
just because the service returned it. TLS transport trust and PDF signer trust
are distinct.

The custom sample protocol matches Java `HttpContainerProvider`:

- `POST` the raw 32-byte document digest, not hex, Base64 or a JSON object.
- `Content-Type: application/octet-stream`.
- `Accept: application/pkcs7-signature`.
- `X-Signature-Digest-Algorithm: SHA256`.
- Optional `Authorization: Bearer ...` from `SAMPLE_CONTAINER_BEARER_TOKEN` only.
- Require HTTP **200** and a binary DER detached CMS response.

This is an example protocol, not a universal HSM or cloud-provider API. Adapt the
provider to your real service's authentication and CMS contract. Redirects are
disabled. A 20-second deadline covers both headers and the streamed response
body, whose size is limited to **1 MiB**, even without `Content-Length`. Non-200
responses, oversized responses, timeouts and exceptions become
`CPDFSignatureContainerResult.FromError(...)`. Response bodies, URLs and secret
values are not logged. Only ordinary HTTP(S) URLs are allowed; credentials in
URL user information are rejected, and bearer authentication requires HTTPS.

## Output and validation

The output is `signed.pdf` under `--out` (default
`Output/SignatureContainerTest` under the current working directory). Use a new
output directory for each run if you need to retain previous results. The field
is `ExternalContainerSignature`, invisible by default. Add `--visible` for a text
appearance on page 1. `VerifyAfterSign` is deliberately false: the sample performs
an independent validation of the actual saved PDF and explicitly requires an
`integrity.valid` report for this field. Signing success alone is insufficient.

The PDF reserves 65,536 bytes for the returned CMS; the 1 MiB HTTP safety limit
does not enlarge that PDF reservation. A larger CMS may be rejected by signing.
For encrypted input use `--password` or `COMPDFKIT_PDF_PASSWORD`; independent
validation opens the output with the same password. Revocation network checks
are not enabled by this sample. Inspect all reported validation items: valid
integrity does not mean that certificate trust, revocation or LTV was established.

The local callback creates an **ordinary detached PKCS#7 signature**, without a
TSA or DSS. This sample does not upgrade to PAdES LT/LTA. An external service may
supply its own signed attributes or timestamps, but neither HTTP success nor a
valid integrity result proves LT/LTA compliance. Use `--help` for common options.
