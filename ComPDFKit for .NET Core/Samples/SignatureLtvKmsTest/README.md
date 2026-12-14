# PAdES, LTV inspection and AWS KMS signatures

A .NET 8 / C# 7.3 sample for the advanced digital-signature APIs. The default is an **invisible PAdES Baseline B** signature using a locally generated self-signed PKCS#12 identity. It does not contact a TSA, OCSP responder, CRL server or KMS endpoint by default. No DLLs are replaced, certificates installed, or external scripts launched by this sample.

## SDK prerequisites

Use a signature-enabled SDK license and **matching current managed and native libraries** for the process architecture and operating system. The old SDK package's `Lib` assembly can lack these new APIs: do not assume this sample can build or run against that assembly. New signature functionality can be exercised with a matching **CurrentCore** build. The native directory must contain the correctly named platform library and its required dependencies; a Windows process cannot load a Linux `.so`.

Run commands from the `Samples` directory. The invocation shape is:

```text
dotnet run --project SignatureLtvKmsTest/CS -- [args]
```

Override the library selection without modifying the package's `Lib` directory:

```text
dotnet run --project SignatureLtvKmsTest/CS -p:ComPDFKitManagedAssembly="<current-core-managed-directory>/ComPDFKit.NET.dll" -p:ComPDFKitNativeDirectory="<matching-native-directory>" -- --profile B
```

Replace the placeholders with real absolute paths. Add these same `-p:` properties **before** `--` to the commands below when the package defaults are not the required build. `--help` lists the sample options. Shared options include `--license <license.xml>`, `--pdf <input.pdf>`, `--password <PDF-open-password>`, and `--out <output-directory>`. Without `--pdf`, the project-provided `CommonFivePage.pdf` is used. Outputs default to `Output/SignatureLtvKmsTest` relative to the working directory.

## PAdES creation

```text
dotnet run --project SignatureLtvKmsTest/CS -- --profile B
dotnet run --project SignatureLtvKmsTest/CS -- --profile B --visible
```

The demo identity is written as `demo-signer.p12` with the test-only password `sample-only`; a corresponding `demo-trust.pem` is used solely as a local test anchor. These are not production credentials and do not prove a CA-validated or publicly trusted identity. Supply your own identity with `--p12 <identity.p12> --p12-password <password>` (or `COMPDFKIT_P12_PASSWORD`), and supply appropriate trust anchors with `--trust <PEM-bundle-or-hashed-directory>`. Avoid exposing real passwords through command-line history.

Profiles `T`, `LT` and `LTA` require a non-empty `--tsa`; missing configuration is an error, never an implicit downgrade to B:

```text
dotnet run --project SignatureLtvKmsTest/CS -- --profile T --tsa "https://<your-tsa>/" --p12 "<identity.p12>" --trust "<anchors.pem>"
dotnet run --project SignatureLtvKmsTest/CS -- --profile LT --tsa "https://<your-tsa>/" --p12 "<identity.p12>" --trust "<anchors.pem>" --revocation
dotnet run --project SignatureLtvKmsTest/CS -- --profile LTA --tsa "https://<signing-tsa>/" --lta-tsa "https://<archival-tsa>/" --p12 "<identity.p12>" --trust "<anchors.pem>" --revocation
```

Provide the PKCS#12 password securely through `COMPDFKIT_P12_PASSWORD` or explicitly through `--p12-password`. `--lta-tsa` optionally selects a different document-timestamp TSA; otherwise LTA reuses `--tsa`. `--visible` places a text appearance on page zero; invisibility is independent of the requested PAdES profile.

The stages use distinct paths, never a full rewrite of an already signed output:

| Requested profile | Final output |
| --- | --- |
| B or T | `pades-signed.pdf` |
| LT | `pades-lt.pdf`, after the signed stage |
| LTA | `pades-lta.pdf`, after signed and LT stages |

The SDK writes the stages. Earlier intermediate files may remain if a later stage fails. Check `Success`, errors, warnings and `FinalPath`, not file existence alone. The sample also prints and checks the attached `ValidationResult`, which does not itself change the creation result's `Success`.

LT/LTA enable automatic signer/timestamp evidence collection and AIA chain completion, which may access OCSP, CRL and certificate URLs in addition to TSA endpoints. Final validation automatically requests revocation checks for LT/LTA and for prolongation; `--revocation` can also enable them for B/T. The sample requires the corresponding `pades.baseline_b/t/lt/lta.valid` finding to be Valid instead of treating successful file creation as profile conformance. An ordinary self-signed demo certificate usually cannot supply the production revocation evidence needed for a genuine LT/LTA workflow. A TSA URL alone does not guarantee LT/LTA conformance. Configure proxy environment variables deliberately; the native client may use `HTTPS_PROXY` / `HTTP_PROXY`.

## Existing signatures: prolongation and inspection

```text
dotnet run --project SignatureLtvKmsTest/CS -- --mode prolong --pdf "<already-signed.pdf>" --trust "<anchors.pem>"
dotnet run --project SignatureLtvKmsTest/CS -- --mode prolong --pdf "<already-signed.pdf>" --tsa "https://<your-tsa>/" --trust "<anchors.pem>" --revocation
dotnet run --project SignatureLtvKmsTest/CS -- --mode inspect --pdf "<signed-with-dss.pdf>"
```

`prolong` requires a signed, **unencrypted** input: the path-based `ProlongLtv` API has no PDF password parameter. It updates LT evidence into `prolong-lt.pdf`; supplying `--tsa` also appends a document timestamp into `prolong-lta.pdf`. Prolongation may fetch certificate and revocation material even without a TSA. It does not modify the input file.

`inspect` calls `InspectDss`, `AssessReadiness`, then `InspectVri` for every discovered VRI key. It prints material counts, missing material, errors and warnings without fetching network evidence. Encrypted input can be opened with `--password`. Presence of DSS/VRI or `LtvReady` means material is present, not that the signatures, responses, certificate chains or identities are trusted.

## Explicit AWS KMS modes

These modes require your own asymmetric RSA signing key, enabled AWS KMS endpoint and authorization. Credentials are read **only** from `AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY` and optional `AWS_SESSION_TOKEN`; none are embedded in the source or printed. This is explicit configuration, not an automatic AWS credential-provider chain. Refresh temporary credentials outside the sample. Remote requests can incur charges.

```text
dotnet run --project SignatureLtvKmsTest/CS -- --mode public-key --endpoint "https://kms.<region>.amazonaws.com" --region "<region>" --key-id "<key-ARN>"
dotnet run --project SignatureLtvKmsTest/CS -- --mode csr --endpoint "https://kms.<region>.amazonaws.com" --region "<region>" --key-id "<key-ARN>" --common-name "Sample Signer"
dotnet run --project SignatureLtvKmsTest/CS -- --mode kms --endpoint "https://kms.<region>.amazonaws.com" --region "<region>" --key-id "<key-ARN>" --signer-cert "<signer.der>" --chain "<intermediate.der>;<root.der>" --trust "<anchors.pem>"
```

`public-key` writes DER SubjectPublicKeyInfo to `kms-public-key.der`. `csr` writes a DER certificate signing request to `kms-request.der`; it is not an issued certificate. Both operations use the same explicit endpoint, region, key ID and environment credentials as signing.

`kms` requires one **DER X.509 signer certificate** whose public key matches the KMS key. `--chain` is an optional semicolon-separated list of individual DER certificates, not a PEM bundle or PKCS#12 file. `AllowSelfSignedCertificateFallback` is explicitly `false`. The sample fixes `RSASSA_PKCS1_V1_5_SHA_256`, `DIGEST` and SHA-256, and writes `kms-signed.pdf`. This is an **ordinary detached PKCS#7 signature**, not a PAdES B/T/LT/LTA workflow. KMS key possession and successful signing do not independently establish certificate trust or the signer's identity.

## Interpreting validation and verification status

The sample checks positive integrity findings and rejects explicitly `Invalid` findings. When trust anchors are configured, it also requires positive chain validation. Without an established chain it prints a warning; an overall `Valid`, `Indeterminate`, `NotChecked` or other unknown result must never be described as proof of trusted identity. Trusting the local demo certificate only establishes that particular test relationship. TSA certificates and the signer can need different trust anchors, so a TSA-enabled demo may fail validation until the supplied trust bundle covers both.

No real TSA or AWS KMS requests were executed while preparing this sample. You must provide and test your own services, certificates and credentials in an approved network environment.

The PAdES modes print `IsLtvEnabled()` and `HasEmbeddedTimestamp()` for every report of the final output. `--mode inspect` also prints each signature's `CPDFSignature.GetVriKey(path)` and whether DSS/VRI has an entry for it.
