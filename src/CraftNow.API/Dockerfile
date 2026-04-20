# syntax=docker/dockerfile:1

# ---- build stage ----
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj files first to leverage Docker's layer cache for `dotnet restore`.
COPY src/CraftNow.API/CraftNow.API.csproj src/CraftNow.API/
RUN dotnet restore src/CraftNow.API/CraftNow.API.csproj

# Now copy the rest of the source tree and publish.
COPY . .
WORKDIR /src/src/CraftNow.API
RUN dotnet publish CraftNow.API.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---- runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Non-root user for a tighter security posture (Azure App Service runs containers as root by default,
# but a non-root user is a nice extra belt-and-suspenders for any generic container host).
RUN useradd --system --uid 1001 --home /app appuser \
    && mkdir -p /app/wwwroot/uploads \
    && chown -R appuser:appuser /app
USER appuser

COPY --from=build --chown=appuser:appuser /app/publish ./

ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080

# Azure/Kubernetes probes should use /healthz (liveness) and /readyz (DB-backed readiness).
HEALTHCHECK --interval=30s --timeout=3s --start-period=15s --retries=3 \
    CMD wget -qO- http://127.0.0.1:8080/healthz || exit 1

ENTRYPOINT ["dotnet", "CraftNow.API.dll"]
