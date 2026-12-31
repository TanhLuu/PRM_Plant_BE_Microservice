# Build from the repository root: docker build -f Core_Service/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Shared/ Shared/
COPY Core_Service/ Core_Service/
RUN dotnet publish Core_Service/PlantCare.Core.Api/PlantCare.Core.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
USER app
EXPOSE 5005 5007
ENTRYPOINT ["dotnet", "PlantCare.Core.Api.dll"]
