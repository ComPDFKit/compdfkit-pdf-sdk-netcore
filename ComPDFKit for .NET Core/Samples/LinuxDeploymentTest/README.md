# Linux x64 deployment check

`LinuxDeploymentTest` checks that ComPDFKit .NET Core runs in a target environment: a Linux x64 server, a Docker container or an AWS Fargate / Amazon ECS task. Run it in the image you are going to deploy. It does not use the network.

## Checks

| Check | Why it matters |
|---|---|
| 64-bit x64 process | `ComPDFKitNative.so` is built for x86_64 only; ARM64 (AWS Graviton) is not supported |
| glibc, not musl | Alpine and other musl distributions are not supported |
| Fonts installed | Fontconfig must find at least one font to render or add text |
| Native library next to `ComPDFKit.NET.dll` | `LoadNativeLibrary()` looks in that folder |
| Offline license verified | The license file is read and verified without a network |
| Output directory writable | Fargate task storage is ephemeral; `/tmp` or a mounted volume must be writable |
| Open, save and reopen a PDF | Basic document I/O |
| Invisible PAdES-B signature and validation | Exercises the statically linked OpenSSL 3; also detects managed/native builds from different releases (the field name must read back intact) |

Each check prints `[PASS]` or `[FAIL]` with a hint. The exit code is `0` only when every check passes, so the program can be used as a container health or start-up check.

## Run in Docker

Build from the SDK package root, the folder that contains `Lib` and `Samples`:

```bash
docker build --platform linux/amd64 -f Samples/LinuxDeploymentTest/Dockerfile -t compdfkit-linux-check .
```

Run it with the license mounted read-only and the network disabled:

```bash
docker run --rm --platform linux/amd64 --network none -v /path/to/license_key_dotnet.xml:/run/secrets/compdfkit_license.xml:ro compdfkit-linux-check
```

The `Dockerfile`:

- builds with the .NET 8 SDK image and runs on the .NET 8 runtime image (Debian 12); change `NET_VERSION` for another version;
- installs only the system libraries that `ComPDFKitNative.so` needs: `libfontconfig1 libfreetype6 libexpat1 libuuid1 libpng16-16 zlib1g`, plus `fonts-dejavu-core`. No system OpenSSL is needed. Add `fonts-noto-cjk` for Chinese, Japanese or Korean documents;
- runs as the non-root `app` user and writes to `/tmp/compdfkit-check`;
- never copies the license into the image (`Dockerfile.dockerignore`). The license path comes from `COMPDFKIT_LICENSE_FILE`.

Always pass `--platform linux/amd64` when building on Apple Silicon or other ARM machines.

## Run without Docker

On a Linux x64 machine with the .NET runtime installed:

```bash
dotnet run --project Samples/LinuxDeploymentTest/CS -c Release
```

Optional arguments: `--license <file>` (or `COMPDFKIT_LICENSE_FILE`), `--pdf <file>`, `--password <PDF password>`, `--out <directory>`, `--p12 <signer.p12> --p12-password <password>`, `--trust <roots.pem>`.

## AWS Fargate / Amazon ECS

Push the image to Amazon ECR and run it as a one-off task before switching traffic to a new deployment:

- task definition `runtimePlatform`: `operatingSystemFamily: LINUX`, `cpuArchitecture: X86_64`;
- provide the license through AWS Secrets Manager or Systems Manager Parameter Store and write it to the path in `COMPDFKIT_LICENSE_FILE`;
- check the task's exit code and logs; `0` means the environment is ready.

See the developer guide, Sections 2.3.3 and 2.3.4, for the full deployment description.

## Verification

2026-11-19, image built by this `Dockerfile` (Debian 12, .NET 8.0.34, `--network none`), `Lib` of 2026-11-17: all 15 checks passed. Without a mounted license the program exits with code 1.

The signature uses a self-signed demo identity created at run time. It is for this check only and is not trusted by PDF readers.
