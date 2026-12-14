# RFC 3161 timestamp sample

A .NET 8 / C# 7.3 sample covering standalone timestamp tokens, PDF document timestamps and embedded PAdES Baseline T signature timestamps. **Without `--tsa`, the program prints `SKIPPED`, shows usage and returns 0.** That result means no request was made, not that a timestamp or network test succeeded. This preflight does not initialize the native SDK or check a license.

## Build and library selection

Run from the `Samples` directory:

```text
dotnet run --project SignatureTimestampTest/CS -- [args]
```

The project builds against this package's `Lib`, which contains the required 3.2.0 signature APIs. To use another SDK build, select it with these properties instead of replacing files in `Lib`; always use a managed assembly and a native library from the same release:

```text
dotnet run --project SignatureTimestampTest/CS -p:ComPDFKitManagedAssembly="<current-core-managed-directory>/ComPDFKit.NET.dll" -p:ComPDFKitNativeDirectory="<matching-native-directory>" -- --help
```

Replace the placeholders with absolute paths. Add these same `-p:` properties **before** `--` to other invocations when needed. Use matching operating-system and architecture binaries and include the native library's dependencies. A Windows process cannot load a Linux `.so`. There is no `CurrentCore` MSBuild switch; the two explicit path properties select the intended libraries.

Configured runs require a signature-enabled license; pass `--license <license.xml>` or set `COMPDFKIT_LICENSE_FILE`. Other shared options include `--pdf <input.pdf>`, `--password <PDF-open-password>`, `--out <directory>`, `--trust <PEM-bundle-or-hashed-certificate-directory>` and `--revocation`. Outputs default to `Output/SignatureTimestampTest` relative to the working directory. For PDF-modifying modes, the project-provided `CommonFivePage.pdf` is used when `--pdf` is omitted.

## No configured TSA

```text
dotnet run --project SignatureTimestampTest/CS --
```

Once built with compatible libraries, this prints the explicit skip message and help, creates no timestamp and makes no network request. `--help` is also handled before SDK initialization. The sample never starts an external script or a local test TSA automatically.

## Standalone tokens: `data` and `digest`

```text
dotnet run --project SignatureTimestampTest/CS -- --tsa "https://<your-tsa>/"
dotnet run --project SignatureTimestampTest/CS -- --mode data --tsa "https://<your-tsa>/" --pdf "<input.pdf>" --policy "<policy-OID>" --nonce true --request-cert true --max-response 10485760
dotnet run --project SignatureTimestampTest/CS -- --mode digest --tsa "https://<your-tsa>/" --pdf "<input.pdf>"
```

`data` is the default mode. With `--pdf`, both modes use the file's raw bytes. Without it they use a small built-in UTF-8 demonstration string; they do not silently open the default test PDF in token modes.

- `data` calls `TimestampData`, which hashes the original input with SHA-256.
- `digest` hashes those original bytes **once** with SHA-256 and passes the resulting 32 bytes to `TimestampDigest`. Do not pass a digest to `TimestampData` unless you intentionally want a second hash.
- Successful responses write `data-token.der` or `digest-token.der`. These are DER RFC 3161 **TimeStampToken** values, not the complete HTTP response, CMS to sign a PDF, or a timestamped PDF.
- The sample prints `Success`, TSA `GenTime`, `ErrorCode` and `ErrorMessage`, and fails if no token is returned. Receiving a token alone is not a demonstration of externally trusted TSA identity.

### Request options

| Argument | Default | Scope |
| --- | --- | --- |
| `--tsa <URL>` | None; unconfigured run skips | All modes |
| `--timeout <seconds>` | 20; positive integer | All modes |
| `--retries <count>` | 0; nonnegative integer | All modes |
| `--proxy <URL>` | Empty; may use proxy environment | All modes |
| `--policy <OID>` | Empty; TSA default policy | `data` / `digest` only |
| `--nonce true\|false` | `true` | `data` / `digest` only |
| `--request-cert true\|false` | `true` | `data` / `digest` only |
| `--max-response <bytes>` | 10485760; positive integer | `data` / `digest` only |

All four modes use SHA-256. An empty explicit proxy does not guarantee direct transport: native HTTP handling may use `HTTPS_PROXY` / `HTTP_PROXY`. Configure the process environment intentionally. Only a standard RFC 3161 TSA service is assumed; no custom authenticated TSA protocol is implemented.

## PDF document timestamp: `document`

```text
dotnet run --project SignatureTimestampTest/CS -- --mode document --tsa "https://<your-tsa>/" --pdf "<source.pdf>" --trust "<tsa-anchors.pem>"
```

The sample opens the source document, calls `CPDFTimestampService.AddDocumentTimestamp(document, sourcePath, outputPath, options, signatureOptions)` and releases the document in `finally`. It writes a separate `document-timestamp.pdf` with an invisible `DocumentTimestampDemo` field and `/SubFilter /ETSI.RFC3161`. It uses SHA-256 and reserves 65536 bytes for the container. This timestamps the PDF byte range, not the value of an approval signature. No PKCS#12 signing identity is needed.

For this entry point only TSA URL, transport settings and digest are forwarded from `CPDFTimestampOptions`. **Policy, nonce, certificate-request and response-size options are not forwarded.** The sample rejects explicit overrides of those four token-only controls in `document` mode rather than implying that they take effect. The native workflow uses its defaults. The TSA settings in `CPDFSignatureOptions` are not used by `AddDocumentTimestamp`.

The output is reopened, its timestamp source must be `Document`, and its detailed validation report is printed and checked. Input and output must be different files. The sample does not perform a subsequent full save of already signed output.

## Embedded signature timestamp: `embedded`

```text
dotnet run --project SignatureTimestampTest/CS -- --mode embedded --tsa "https://<your-tsa>/" --trust "<signer-and-tsa-anchors.pem>"
dotnet run --project SignatureTimestampTest/CS -- --mode embedded --tsa "https://<your-tsa>/" --p12 "<identity.p12>" --trust "<signer-and-tsa-anchors.pem>" --revocation
```

This uses `CPDFPadesSigner.Create` with `BaselineT`, an invisible `EmbeddedTimestampDemo` approval signature and the requested signing TSA. The signature timestamp covers the signature value and is embedded in the signature's CMS container; it is not a separate document-timestamp field. Output is `embedded-timestamp.pdf`. No LT/LTA stages or revocation-evidence collection are requested by creation, and token-only overrides listed above are rejected here too.

Without `--p12`, the shared helper creates a self-signed demo PKCS#12 identity (`demo-signer.p12`, test-only password `sample-only`) and its local test anchor. This is **not** a CA-validated or publicly trusted identity. With a real PKCS#12 identity, supply its password through `COMPDFKIT_P12_PASSWORD` or `--p12-password`; avoid putting real passwords in shell history. The supplied trust bundle must be appropriate for the signer and TSA. A freshly generated demo certificate will not automatically appear in a preexisting trust bundle; inspect the generated `demo-trust.pem` or use your own identity and trust configuration deliberately.

The output is reopened and the timestamp source must be `Embedded`. The sample prints the attached PAdES validation report, `HasEmbeddedTimestamp()` and detailed timestamp findings, and requires a positive timestamp finding. Timestamp **presence/source is not a trust decision**. `--revocation` requests additional validation checks and can access OCSP/CRL services.

## Trust and verification limits

PDF validation requires positive signature-integrity findings and rejects explicit `Invalid` findings. When a trust path is configured, positive certificate-chain validation is also required. Without an established chain the sample prints a warning. An overall `Valid`, an unknown/not-checked chain result, timestamp source, successful TSA transport or `GenTime` must never be presented as proof of trusted TSA or signer identity. Validate the certificate path, timestamp findings and applicable revocation evidence against your policy.

No real TSA requests were executed while preparing these examples. You must provide and test a reachable TSA, suitable trust anchors and any necessary credentials/network policy yourself. These commands do not claim availability of a public endpoint or successful service integration. No package DLL is replaced by the sample.
