# docker build --target export --output type=local,dest=./dist .
FROM ubuntu:20.04 AS build   
ARG DEBIAN_FRONTEND=noninteractive
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1
RUN apt-get update && apt-get install -y --no-install-recommends \
      wget ca-certificates clang zlib1g-dev libssl-dev \
 && wget https://dot.net/v1/dotnet-install.sh \
 && bash dotnet-install.sh --channel 11.0 --install-dir /usr/share/dotnet \
 && ln -s /usr/share/dotnet/dotnet /usr/bin/dotnet
WORKDIR /src
COPY . .
RUN dotnet publish Cli/Cli.csproj -c Release -r linux-x64 -o /out

FROM scratch AS export
COPY --from=build /out/ /
