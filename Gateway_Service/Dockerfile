# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project file and restore dependencies
COPY Gateway_Service/PlantCare.Gateway.Api/PlantCare.Gateway.Api.csproj Gateway_Service/PlantCare.Gateway.Api/
COPY Gateway_Service/PlantCare.Gateway.Infrastructure/PlantCare.Gateway.Infrastructure.csproj Gateway_Service/PlantCare.Gateway.Infrastructure/

RUN dotnet restore Gateway_Service/PlantCare.Gateway.Api/PlantCare.Gateway.Api.csproj

# Copy all source code
COPY Gateway_Service/PlantCare.Gateway.Api/ Gateway_Service/PlantCare.Gateway.Api/
COPY Gateway_Service/PlantCare.Gateway.Infrastructure/ Gateway_Service/PlantCare.Gateway.Infrastructure/

WORKDIR /src/Gateway_Service/PlantCare.Gateway.Api
RUN dotnet build PlantCare.Gateway.Api.csproj -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish PlantCare.Gateway.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:52020

EXPOSE 52020

# Copy published output
COPY --from=publish /app/publish .

# Copy ocelot.json config
COPY Gateway_Service/PlantCare.Gateway.Api/ocelot.json /app/ocelot.json

ENTRYPOINT ["dotnet", "PlantCare.Gateway.Api.dll"]
