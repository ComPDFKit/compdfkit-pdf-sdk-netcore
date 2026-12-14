# Two-phase external signing

Prepare freezes the PDF byte ranges and signature attributes and returns a digest and session. An external signer signs the digest, then Fill inserts the response. The default roundtrip uses .NET RSA with a demo PKCS#12 identity in place of a production HSM. It does not call a TSA or external service.

Run from `Samples`. The sample builds against this package's `Lib`, which contains the required 3.2.0 APIs (see `README_SIGNATURES.md`). To use another SDK build, set `-p:ComPDFKitManagedAssembly="/path/ComPDFKit.NET.dll" -p:ComPDFKitNativeDirectory="/path/native"` before `--`.

```bash
dotnet run --project SignatureTwoPhaseTest/CS
```

SignedAttributes is the default. Use DocumentDigest and a complete local demo CMS instead:

```bash
dotnet run --project SignatureTwoPhaseTest/CS -- --hash-mode document --fill container --out ./Output/CmsRoundtrip
```

Use memory-buffer Prepare/Fill:

```bash
dotnet run --project SignatureTwoPhaseTest/CS -- --memory --out ./Output/MemoryRoundtrip
```

## Separate processes / real external signing

```bash
dotnet run --project SignatureTwoPhaseTest/CS -- --mode prepare --hash-mode attributes --signer-cert signer.der --chain "issuer.der;root.der" --out ./Output/Transaction1
```

Send `hash-to-sign.bin` to a digest-signing operation using the matching private key and algorithm. Do not hash it again, sign its Base64 spelling, or send a raw RSA result to a container API. Then:

```bash
dotnet run --project SignatureTwoPhaseTest/CS -- --mode fill --signature response.bin --trust roots.pem --out ./Output/Transaction1
```

For a complete detached CMS returned by a service, Prepare **must** use `--hash-mode document`. Send `document-digest.bin` to that service, and fill with:

```bash
dotnet run --project SignatureTwoPhaseTest/CS -- --mode fill --fill container --container response.der --trust roots.pem --out ./Output/CmsTransaction
```

The raw signing mode supports `--digest SHA256|SHA384|SHA512`. The small local CMS demo only supports SHA256; externally supplied containers may use the session's selected algorithm. `--signer-cert` and `--chain` expect DER certificates. Raw DocumentDigest filling uses those saved certificate bytes; SignedAttributes freezes them at Prepare.

Keep all transaction files together and unchanged: `prepared.pdf`, `session.txt`, `transaction.json`, `hash-to-sign.bin`, `document-digest.bin`, `signed-attributes.der`, `signer.der`. `transaction.json` records the prepared-file hash, field, capacity, digest and public certificate chain; it contains no PDF password or private key. Fill verifies the full prepared-file hash before calling SDK. Do not rewrite, re-encrypt, linearize or truncate prepared.pdf. A larger CMS requires a new Prepare and a new external signature.

Fill writes `signed.pdf` (or writes returned `OutputData` in `--memory` mode) and requests post-fill validation. That validation is a separate outcome from Fill.Success; the sample checks and prints it. For encrypted input use `--password` / `COMPDFKIT_PDF_PASSWORD` at Prepare and again at Fill for output validation. A local demonstration resumed in another process must keep its original `demo-signer.p12`; never regenerate a key in the middle of a transaction.

## Timestamps through the offline JSON exchange (`--tsa`)

`--tsa <RFC 3161 URL>` adds both timestamps without letting the SDK contact the TSA. For each timestamp the sample writes `<kind>-timestamp.request.json`, passes it to the gateway code in `SignatureCommon/OfflineTimestampClient.cs` (which builds the RFC 3161 request and calls the URL), and reads `<kind>-timestamp.response.json` back. Replace `OfflineTimestampClient.Send` for a TSA that needs its own JSON envelope, account or request signature.

1. **Signature timestamp (PAdES-B-T)**, after the external signature:
   - raw signature value (`--fill value`): `CPDFExternalSignSession.GetSignatureTimestampImprint` → request → token in `CPDFExternalSignFillOptions.SignatureTimestampToken`;
   - complete CMS (`--fill container`): `CPDFOfflineTimestampRequest.ForContainer` (same imprint as `GetContainerTimestampImprint`) → token → `CPDFExternalSignSession.AttachSignatureTimestamp` → `FillWithContainer`.
2. **Document timestamp**, after Fill: Prepare with `Kind = CPDFExternalSignKind.DocumentTimestamp` → `CPDFOfflineTimestampRequest.ForDocumentTimestamp` → `FillWithTimestampToken`. With `--memory` the byte-array overloads are used. Output: `timestamped.pdf`.

```bash
dotnet run --project SignatureTwoPhaseTest/CS -- --tsa http://your-tsa.example/tsa --trust roots-and-tsa.pem --out ./Output/Timestamped
dotnet run --project SignatureTwoPhaseTest/CS -- --tsa http://your-tsa.example/tsa --hash-mode document --fill container --memory --trust roots-and-tsa.pem --out ./Output/CmsTimestamped
```

`--trust` must also contain the TSA's root; otherwise the strict check reports `timestamp.embedded.trust_chain.failed` and the sample fails on purpose.

After Fill the sample prints the signature's DSS/VRI key: `CPDFSignature.GetVriKey(path)`, or `GetContents(pdfBytes)` + `CPDFLtvService.ComputeVriKey` in `--memory` mode.
