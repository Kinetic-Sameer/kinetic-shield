# Build stage: has the SDK, and is thrown away after publish.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Copy only what restore needs first, so Docker reuses the package layer until a project file changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/KineticShield.Domain/*.csproj src/KineticShield.Domain/
COPY src/KineticShield.Application/*.csproj src/KineticShield.Application/
COPY src/KineticShield.Infrastructure/*.csproj src/KineticShield.Infrastructure/
COPY src/KineticShield.Api/*.csproj src/KineticShield.Api/
RUN dotnet restore src/KineticShield.Api

COPY .editorconfig ./
COPY src/ src/
RUN dotnet publish src/KineticShield.Api --no-restore --configuration Release --output /app

# Runtime stage: no SDK or source code, and runs as the image's built-in non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "KineticShield.Api.dll"]
