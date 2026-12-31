# Build from the repository root: docker build -f Gateway_Service/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Gateway_Service/ Gateway_Service/
RUN dotnet publish Gateway_Service/PlantCare.Gateway.Api/PlantCare.Gateway.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
USER app
ENV ASPNETCORE_HTTP_PORTS=52020
EXPOSE 52020
ENTRYPOINT ["dotnet", "PlantCare.Gateway.Api.dll"]
