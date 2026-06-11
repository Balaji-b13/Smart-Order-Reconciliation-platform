# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files and restore (layer-cached until deps change)
COPY src/SmartRecon.Domain/SmartRecon.Domain.csproj           src/SmartRecon.Domain/
COPY src/SmartRecon.Application/SmartRecon.Application.csproj src/SmartRecon.Application/
COPY src/SmartRecon.Infrastructure/SmartRecon.Infrastructure.csproj src/SmartRecon.Infrastructure/
COPY src/SmartRecon.API/SmartRecon.API.csproj                 src/SmartRecon.API/

# Restore only the API project (transitively restores all dependencies, skips test project)
RUN dotnet restore src/SmartRecon.API/SmartRecon.API.csproj

# Copy source and build
COPY src/ src/
RUN dotnet publish src/SmartRecon.API/SmartRecon.API.csproj \
    -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

# Non-root user for security
RUN adduser --disabled-password --gecos "" appuser && chown appuser /app
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:5000

EXPOSE 5000
ENTRYPOINT ["dotnet", "SmartRecon.API.dll"]
