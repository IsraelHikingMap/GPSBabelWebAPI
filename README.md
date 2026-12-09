# GPSBabelWebAPI
This repository holds the key building blocks to create the GPSBabel web API based on docker.

It uses ASP.NET Core to run the server to receive HTTP calls. It builds GPSBabel 1.7.0 from source, the last release that still has the Naviguide (.twl) and CompeGPS formats. This project can't be tested locally if gpsbabel in not installed globally - therefore it is advised to build the docker image and run it to get it working:

```
docker build -t gpsbabel-webapi .
docker run -p 11987:80 gpsbabel-webapi
```
Now surf to localhost:11987/scalar/ to get a simple UI to interact with gpsbabel, the OpenAPI document is at localhost:11987/openapi/v1.json

This is a very simple project aimed to make GPSBabel a micro service that does not run from command line. For that purpose this project uses Docker.

Please note that this implementation hold a security risk for parameters variable so this service should not be exposed publicly!

The image is published to the GitHub Container Registry for both `linux/amd64` and `linux/arm64`:

```
docker run -p 11987:80 ghcr.io/israelhikingmap/gpsbabelwebapi
```