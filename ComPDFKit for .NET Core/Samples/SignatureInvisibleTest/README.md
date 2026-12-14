# Invisible signatures

Creates a zero-size signature field, signs it with PKCS#12, reopens the exact output and prints the detailed verification report. The default uses a locally generated self-signed demo identity and no TSA/network services. It does not install any system certificate.

Run from `Samples` with a current managed/native SDK pair (see `README_SIGNATURES.md`):

```bash
dotnet run --project SignatureInvisibleTest/CS
```

Use the high-level PAdES baseline-B invisible flow instead:

```bash
dotnet run --project SignatureInvisibleTest/CS -- --mode pades --out ./Output/InvisiblePades
```

For an issued identity, add `--p12 signer.p12 --trust roots.pem`; provide its password with `COMPDFKIT_P12_PASSWORD` or `--p12-password`. `--pdf` and `--out` select source and output paths; `--license` or `COMPDFKIT_LICENSE_FILE` selects the valid .NET Core license. To use a newer SDK outside the package, pass `-p:ComPDFKitManagedAssembly="/path/ComPDFKit.NET.dll" -p:ComPDFKitNativeDirectory="/path/native"` before `--`.

The field variant expects unsigned input because it creates and fully saves an intermediate unsigned-field PDF. It writes `CRect(0,0,0,0)` and no AP, then reopens that field for signing with `CPDFSignaturePermissionsForbidChange`. The PAdES variant sets `Visible=false` and an empty rectangle. Do not hide an already signed field by rewriting its appearance.

`invisible-signed.pdf` should show a signature in a viewer's signatures panel without drawing on the page. Successful creation or `OverallStatus=Valid` alone does not establish identity trust. Review the printed integrity, permissions, chain and validity checks. No trusted signing time, revocation or LT/LTA is established by this offline example.
