# Encrypted PDF external signing

The offline default creates an AES-256 encrypted copy of the bundled PDF (demo open password `sample-open-pw`), opens it with the password, prepares and fills an external signature, adds DSS/VRI and saves that update incrementally. It then confirms:

- The output is still password-encrypted.
- The signed input file was not changed.
- The DSS output starts with all original signed bytes and appends an incremental revision.
- The original signature still has valid integrity after adding DSS.

Run from `Samples`:

```bash
dotnet run --project SignatureEncryptedExternalTest/CS
```

The sample builds against this package's `Lib`, which contains the required 3.2.0 APIs. To use another SDK build, pass `-p:ComPDFKitManagedAssembly="/path/ComPDFKit.NET.dll" -p:ComPDFKitNativeDirectory="/path/native"` before `--`. See `README_SIGNATURES.md` for licensing and common options.

Use existing encrypted input and an issued identity:

```bash
dotnet run --project SignatureEncryptedExternalTest/CS -- --pdf encrypted.pdf --p12 signer.p12 --trust roots.pem --out ./Output/Encrypted
```

Provide `COMPDFKIT_PDF_PASSWORD` and `COMPDFKIT_P12_PASSWORD` (or the corresponding `--password` / `--p12-password` options). The passwords are not stored in the session or sent to an external signer. `--memory` uses the byte-array Prepare/Fill overloads. For a real remote approval workflow, use `SignatureTwoPhaseTest` prepare/fill modes with encrypted input instead of the local roundtrip.

The sample obtains the actual DER signature container from the known Prepare placeholder offset, computes its VRI association through AddDss, and adds the signer certificate. Optional `--crl response.crl` / `--ocsp response.der` add caller-supplied DER evidence. Adding certificates alone is **not** PAdES-LT and readiness may remain false; responses must match the certificate chain and be cryptographically validated.

## Optional encrypted document timestamp diagnostic

```bash
dotnet run --project SignatureEncryptedExternalTest/CS -- --tsa https://your-tsa.example/tsa --out ./Output/EncryptedTimestamp
```

No TSA or revocation endpoint is contacted by default. Explicitly enabling `--tsa` writes an additional `EncryptedDocumentTimestamp`. The native Core/PDFium build may incorrectly encrypt/decrypt `/Type /DocTimeStamp` `/Contents`, even though ordinary `/Type /Sig` external signatures work. If the document timestamp imprint cannot be verified, the sample prints the limitation and exits **2**, retaining the intermediate outputs for diagnosis. Creation success is never reported as full LTA success.

This is a PDF open password workflow, not two-factor authentication. A local self-signed demo identity establishes no production identity trust and no system/Acrobat trust.
