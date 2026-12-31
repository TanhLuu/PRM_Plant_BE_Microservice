# Build from the repository root: docker build -f AI_Service/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Shared/ Shared/
COPY AI_Service/ AI_Service/
RUN dotnet publish AI_Service/PlantCare.AI.Api/PlantCare.AI.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
USER app
ENV ASPNETCORE_HTTP_PORTS=5006
EXPOSE 5006
ENTRYPOINT ["dotnet", "PlantCare.AI.Api.dll"]
