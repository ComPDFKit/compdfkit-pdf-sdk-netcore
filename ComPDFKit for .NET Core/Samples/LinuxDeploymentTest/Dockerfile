# Linux x64 deployment check for ComPDFKit .NET Core.
# Build from the SDK package root (the folder that contains Lib and Samples):
#   docker build --platform linux/amd64 -f Samples/LinuxDeploymentTest/Dockerfile -t compdfkit-linux-check .
# Run with the license mounted, not copied into the image:
#   docker run --rm --platform linux/amd64 --network none \
#     -v /path/to/license_key_dotnet.xml:/run/secrets/compdfkit_license.xml:ro compdfkit-linux-check

# Do not name this DOTNET_VERSION: the .NET images already define that variable (e.g. 8.0.34).
ARG NET_VERSION=8.0

FROM mcr.microsoft.com/dotnet/sdk:${NET_VERSION} AS build
# Re-declare: an ARG defined before FROM is not visible inside the stage.
ARG NET_VERSION
WORKDIR /src
COPY Lib ./Lib
COPY Samples ./Samples
# Restore explicitly for the selected framework; the samples default to net8.0.
# The license is excluded from the build context (Dockerfile.dockerignore); the shared sample
# project still lists it, so an empty placeholder is created and removed from the output.
RUN rm -rf Samples/*/CS/obj Samples/*/CS/bin \
 && touch Samples/license_key_dotnet.xml \
 && dotnet restore Samples/LinuxDeploymentTest/CS/LinuxDeploymentTest.csproj \
      -r linux-x64 -p:TargetFramework=net${NET_VERSION} \
 && dotnet publish Samples/LinuxDeploymentTest/CS/LinuxDeploymentTest.csproj --no-restore \
      -c Release -r linux-x64 --self-contained false \
      -p:TargetFramework=net${NET_VERSION} -o /app \
 && rm -f /app/license_key_dotnet.xml /app/ComPDFKitNative.dll

FROM mcr.microsoft.com/dotnet/runtime:${NET_VERSION}
# System libraries needed by ComPDFKitNative.so. OpenSSL is linked statically and is not needed.
# For Chinese, Japanese or Korean documents add fonts-noto-cjk.
RUN apt-get update \
 && apt-get install -y --no-install-recommends \
      libfontconfig1 libfreetype6 libexpat1 libuuid1 libpng16-16 zlib1g fonts-dejavu-core \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV COMPDFKIT_LICENSE_FILE=/run/secrets/compdfkit_license.xml
USER app
# Fargate task storage is ephemeral; /tmp is writable for the non-root user.
ENTRYPOINT ["dotnet", "Samples_ComPDFKit.dll", "--out", "/tmp/compdfkit-check"]
