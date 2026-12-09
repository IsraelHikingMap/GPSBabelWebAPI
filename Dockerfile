# syntax=docker/dockerfile:1
# The SDK stage runs on the build machine's own architecture and cross-publishes for the target one, so an arm64
# image does not have to compile under QEMU emulation.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG TARGETARCH
WORKDIR /src
COPY src/GPSBabelWebAPI.csproj .
RUN dotnet restore -a $TARGETARCH
COPY src/ .
RUN dotnet publish -c Release -a $TARGETARCH --no-restore -o /app

# GPSBabel is pinned to 1.7.0, the last release with the naviguide (.twl) and compegps (.rte/.trk) formats - they
# were removed in 1.8.0 and no maintained distribution packages a release that old, so it is built from source on the
# same base as the runtime image to link against the same libraries.
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS gpsbabel
RUN apt-get update \
    && apt-get install -y --no-install-recommends build-essential cmake qtbase5-dev libusb-1.0-0-dev
ADD https://github.com/GPSBabel/gpsbabel.git#gpsbabel_1_7_0 /gpsbabel
WORKDIR /gpsbabel
RUN cmake -B build -DCMAKE_BUILD_TYPE=Release -DCMAKE_POLICY_VERSION_MINIMUM=3.5 \
    && cmake --build build -j$(nproc)

FROM mcr.microsoft.com/dotnet/aspnet:11.0
RUN apt-get update \
    && apt-get install -y --no-install-recommends libqt5core5t64 libusb-1.0-0 curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=gpsbabel /gpsbabel/build/gpsbabel /usr/local/bin/gpsbabel
WORKDIR /app
COPY --from=build /app .
# Port 80 rather than the image's default 8080, so existing deployments that map to 80 keep working.
ENV ASPNETCORE_HTTP_PORTS=80
EXPOSE 80
USER $APP_UID
HEALTHCHECK --interval=5s --timeout=3s CMD curl --fail http://localhost:80/api/health || exit 1
ENTRYPOINT ["dotnet", "GPSBabelWebAPI.dll"]
