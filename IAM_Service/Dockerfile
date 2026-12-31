# Build from the repository root: docker build -f IAM_Service/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Shared/ Shared/
COPY IAM_Service/ IAM_Service/
RUN dotnet publish IAM_Service/PlantCare.IAM.Api/PlantCare.IAM.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
USER app
EXPOSE 5004 50011
ENTRYPOINT ["dotnet", "PlantCare.IAM.Api.dll"]
