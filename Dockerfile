# x86_64 (default):
#   docker build --target export --output type=local,dest=./dist/linux-x64 .
# arm64:
#   docker build --build-arg ARCH=arm64 --target export --output type=local,dest=./dist/linux-arm64 .
ARG BUILD_PLATFORM=linux/amd64
FROM --platform=$BUILD_PLATFORM ubuntu:20.04 AS build

ARG DEBIAN_FRONTEND=noninteractive
ARG ARCH=x64

ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1

RUN set -e; \
    case "$ARCH" in \
      x64) \
        PKGS="zlib1g-dev" ;; \
      arm64) \
        sed -i 's/^deb http/deb [arch=amd64] http/' /etc/apt/sources.list; \
        for s in focal focal-updates focal-security; do \
          echo "deb [arch=arm64] http://ports.ubuntu.com/ubuntu-ports $s main universe"; \
        done > /etc/apt/sources.list.d/arm64.list; \
        dpkg --add-architecture arm64; \
        PKGS="gcc-aarch64-linux-gnu binutils-aarch64-linux-gnu libc6-dev:arm64 zlib1g-dev:arm64" ;; \
      *) \
        echo "Unsupported ARCH '$ARCH' (use x64 or arm64)" >&2; exit 1 ;; \
    esac; \
    apt-get update; \
    apt-get install -y --no-install-recommends wget ca-certificates clang llvm $PKGS; \
    wget https://dot.net/v1/dotnet-install.sh; \
    bash dotnet-install.sh --channel 11.0 --install-dir /usr/share/dotnet; \
    ln -s /usr/share/dotnet/dotnet /usr/bin/dotnet

WORKDIR /src
COPY . .
RUN dotnet publish Cli/Cli.csproj -c Release -r "linux-$ARCH" -o /out

FROM scratch AS export
COPY --from=build /out/ /
