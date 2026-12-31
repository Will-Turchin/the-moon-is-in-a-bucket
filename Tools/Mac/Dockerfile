# Builds and signs the macOS player on Windows. See PackageMac.cmd.
FROM mcr.microsoft.com/dotnet/sdk:10.0
ADD --checksum=sha256:dbe85cedd8ee4217b64e9a0e4c2aef92ab8bcaaa41f20bde99781ff02e600002 \
    https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign/0.29.0/apple-codesign-0.29.0-x86_64-unknown-linux-musl.tar.gz /tmp/rcodesign.tar.gz
RUN tar -xzf /tmp/rcodesign.tar.gz -C /usr/local/bin --strip-components=1 --wildcards '*/rcodesign' \
    && apt-get update && apt-get install -y --no-install-recommends zip unzip && rm -rf /var/lib/apt/lists/*
