FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Add GitHub Packages as NuGet source with token
ARG GH_TOKEN
RUN echo '<?xml version="1.0" encoding="utf-8"?>\
<configuration>\
  <packageSources>\
    <clear />\
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />\
    <add key="github" value="https://nuget.pkg.github.com/TanhLuu/index.json" />\
  </packageSources>\
  <packageSourceCredentials>\
    <github>\
      <add key="Username" value="TanhLuu" />\
      <add key="ClearTextPassword" value="'${GH_TOKEN}'" />\
    </github>\
  </packageSourceCredentials>\
</configuration>' > /src/nuget.config

COPY AI_Service/PlantCare.AI.Api/PlantCare.AI.Api.csproj AI_Service/PlantCare.AI.Api/
COPY AI_Service/PlantCare.AI.Application/PlantCare.AI.Application.csproj AI_Service/PlantCare.AI.Application/
COPY AI_Service/PlantCare.AI.Domain/PlantCare.AI.Domain.csproj AI_Service/PlantCare.AI.Domain/
COPY AI_Service/PlantCare.AI.Infrastructure/PlantCare.AI.Infrastructure.csproj AI_Service/PlantCare.AI.Infrastructure/

RUN dotnet restore AI_Service/PlantCare.AI.Api/PlantCare.AI.Api.csproj

COPY AI_Service/PlantCare.AI.Api/ AI_Service/PlantCare.AI.Api/
COPY AI_Service/PlantCare.AI.Application/ AI_Service/PlantCare.AI.Application/
COPY AI_Service/PlantCare.AI.Domain/ AI_Service/PlantCare.AI.Domain/
COPY AI_Service/PlantCare.AI.Infrastructure/ AI_Service/PlantCare.AI.Infrastructure/

WORKDIR /src/AI_Service/PlantCare.AI.Api
RUN dotnet build PlantCare.AI.Api.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish PlantCare.AI.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:5006
EXPOSE 5006
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PlantCare.AI.Api.dll"]
