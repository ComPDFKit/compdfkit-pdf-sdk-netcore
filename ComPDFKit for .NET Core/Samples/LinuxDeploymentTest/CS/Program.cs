using ComPDFKit.DigitalSign;
using ComPDFKit.NativeMethod;
using ComPDFKit.PDFDocument;
using SignatureSamples;
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace LinuxDeploymentTest
{
    // Deployment smoke test for Linux x64 servers and containers (Docker, AWS Fargate / ECS).
    // Run it in the target image before deploying: it checks the platform, the native library,
    // the offline license, fonts, a writable output directory, PDF open/save and an invisible
    // signature with validation. It never contacts the network.
    internal static class Program
    {
        private const string Usage = @"LinuxDeploymentTest: checks that the SDK runs in this environment.
Options: --license license.xml (or COMPDFKIT_LICENSE_FILE) --pdf input.pdf --out directory
         --password pdf-password --p12 signer.p12 --p12-password password --trust roots.pem
Exit code 0 when every check passes. No network access is used.";

        private static int failures;

        private static int Main(string[] args)
        {
            // Platform checks run before the shared runner so that a wrong architecture or a missing
            // native library is reported clearly instead of as a P/Invoke exception.
            Console.WriteLine("OS: " + RuntimeInformation.OSDescription);
            Console.WriteLine("Architecture: " + RuntimeInformation.ProcessArchitecture + "; .NET " + Environment.Version);
            Report("64-bit x64 process", RuntimeInformation.ProcessArchitecture == Architecture.X64,
                "ComPDFKitNative.so is built for x86_64 only; ARM64 images (for example AWS Graviton) are not supported.");
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                Report("glibc (not musl/Alpine)", !File.Exists("/lib/ld-musl-x86_64.so.1"),
                    "Alpine and other musl distributions are not supported; use a Debian, Ubuntu or RHEL based image.");
                Report("Fontconfig fonts installed", HasFonts(),
                    "Install fontconfig and at least one font package, for example fonts-noto-cjk.");
            }
            string nativePath = Path.Combine(AppContext.BaseDirectory,
                RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "ComPDFKitNative.dll" : "ComPDFKitNative.so");
            Report("Native library next to ComPDFKit.NET.dll", File.Exists(nativePath), "Missing: " + nativePath);
            if (failures > 0) return Finish();

            int exit = SignatureSample.Run("LinuxDeploymentTest", args, Usage, s =>
            {
                // SignatureSample.Run has already loaded the native library and verified the license.
                Report("Offline license verified", true, null);
                Console.WriteLine("SDK version: " + CPDFSDKVerifier.GetSDKVersion());

                string probe = s.OutputPath("write-test.tmp");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                Report("Output directory writable: " + s.OutputDirectory, true, null);

                // Open and save. Encrypted inputs use --password or COMPDFKIT_PDF_PASSWORD.
                string copy = s.OutputPath("saved-copy.pdf");
                CPDFDocument document = s.OpenDocument();
                int pages;
                try
                {
                    pages = document.PageCount;
                    Report("Open PDF (" + pages + " pages)", pages > 0, "The PDF has no pages.");
                    Report("Save a copy", document.WriteToFilePath(copy), "WriteToFilePath failed.");
                }
                finally { document.Release(); }
                CPDFDocument reopened = CPDFDocument.InitWithFilePath(copy);
                try { Report("Reopen the saved copy", reopened != null && reopened.PageCount == pages, "The saved copy could not be reopened."); }
                finally { reopened?.Release(); }

                // Invisible PAdES-B signature and validation. This exercises OpenSSL 3, which is linked
                // statically into the native library; no system libssl/libcrypto is used.
                SignatureIdentity identity = s.Identity;
                string signedPath = s.OutputPath("signed.pdf");
                const string fieldName = "DeploymentCheck";
                document = s.OpenDocument();
                try
                {
                    CPDFPadesResult signed = new CPDFPadesSigner().Create(document, s.InputPath, signedPath, null, null,
                        new CPDFPadesCreateOptions
                        {
                            FieldName = fieldName,
                            PageIndex = 0,
                            Visible = false,
                            Profile = CPDFPadesBaselineProfile.BaselineB,
                            PKCS12Path = identity.P12Path,
                            Password = identity.Password,
                            AutoCollectLtvValidationInfo = false,
                            CompleteChainViaAia = false,
                            VerifyAfterSign = false
                        });
                    Report("Create invisible PAdES-B signature", signed.Success, string.Join("; ", signed.Errors));
                }
                finally { document.Release(); }

                if (File.Exists(signedPath))
                {
                    CPDFSignatureValidationResult validation = CPDFSignatureValidator.Validate(
                        signedPath, s.DocumentPassword, s.ValidationOptions());
                    CPDFSignatureValidationReport report = validation?.Reports.FirstOrDefault(r => r.FieldName == fieldName);
                    // The field name must come back intact: a truncated name means the managed and
                    // native string encodings do not match (mixed SDK builds).
                    Report("Signature field name read back intact", report != null,
                        "No report for '" + fieldName + "'. Use ComPDFKit.NET.dll and ComPDFKitNative.so from the same release.");
                    Report("Signature integrity valid", report != null && report.HasItem("integrity.valid")
                        && report.GetItem("integrity.valid").Status == CPDFValidationStatus.Valid, "integrity.valid is not Valid.");
                    Report("PAdES-B valid", report != null && report.HasItem("pades.baseline_b.valid")
                        && report.GetItem("pades.baseline_b.valid").Status == CPDFValidationStatus.Valid, "pades.baseline_b.valid is not Valid.");
                }
                return Finish();
            });
            return exit != 0 ? exit : (failures > 0 ? 1 : 0);
        }

        private static bool HasFonts()
        {
            string[] roots = { "/usr/share/fonts", "/usr/local/share/fonts", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".fonts") };
            return roots.Any(root => Directory.Exists(root) &&
                Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Any(f =>
                    f.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".otf", StringComparison.OrdinalIgnoreCase) ||
                    f.EndsWith(".ttc", StringComparison.OrdinalIgnoreCase)));
        }

        private static void Report(string check, bool ok, string hint)
        {
            Console.WriteLine((ok ? "[PASS] " : "[FAIL] ") + check);
            if (!ok)
            {
                failures++;
                if (!string.IsNullOrEmpty(hint)) Console.WriteLine("       " + hint);
            }
        }

        private static int Finish()
        {
            Console.WriteLine(failures == 0 ? "All deployment checks passed." : failures + " check(s) failed.");
            return failures == 0 ? 0 : 1;
        }
    }
}
