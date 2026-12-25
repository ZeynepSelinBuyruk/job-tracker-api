FROM node:22-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ .
RUN npm run build -- --outDir dist

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore in its own layer, so changing code does not download the packages again.
COPY Directory.Build.props global.json ./
COPY src/JobTracker.Api/JobTracker.Api.csproj src/JobTracker.Api/
RUN dotnet restore src/JobTracker.Api --use-current-runtime -p:PublishReadyToRun=true

COPY src/ src/
# ReadyToRun compiles ahead of time, so the first requests are fast even on a small server.
RUN dotnet publish src/JobTracker.Api --no-restore --use-current-runtime --no-self-contained \
    -p:PublishReadyToRun=true -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY --from=web /web/dist wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "JobTracker.Api.dll"]
