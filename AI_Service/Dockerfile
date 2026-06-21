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

COPY PlantCare.AI.Api/PlantCare.AI.Api.csproj PlantCare.AI.Api/
COPY PlantCare.AI.Application/PlantCare.AI.Application.csproj PlantCare.AI.Application/
COPY PlantCare.AI.Domain/PlantCare.AI.Domain.csproj PlantCare.AI.Domain/
COPY PlantCare.AI.Infrastructure/PlantCare.AI.Infrastructure.csproj PlantCare.AI.Infrastructure/

RUN dotnet restore PlantCare.AI.Api/PlantCare.AI.Api.csproj

COPY PlantCare.AI.Api/ PlantCare.AI.Api/
COPY PlantCare.AI.Application/ PlantCare.AI.Application/
COPY PlantCare.AI.Domain/ PlantCare.AI.Domain/
COPY PlantCare.AI.Infrastructure/ PlantCare.AI.Infrastructure/

WORKDIR /src/PlantCare.AI.Api
RUN dotnet build PlantCare.AI.Api.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish PlantCare.AI.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PlantCare.AI.Api.dll"]
