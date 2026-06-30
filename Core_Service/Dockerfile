FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:5005
EXPOSE 5005

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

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

COPY ["Core_Service/PlantCare.Core.Api/PlantCare.Core.Api.csproj", "Core_Service/PlantCare.Core.Api/"]
COPY ["Core_Service/PlantCare.Core.Application/PlantCare.Core.Application.csproj", "Core_Service/PlantCare.Core.Application/"]
COPY ["Core_Service/PlantCare.Core.Domain/PlantCare.Core.Domain.csproj", "Core_Service/PlantCare.Core.Domain/"]
COPY ["Core_Service/PlantCare.Core.Infrastructure/PlantCare.Core.Infrastructure.csproj", "Core_Service/PlantCare.Core.Infrastructure/"]
RUN dotnet restore "Core_Service/PlantCare.Core.Api/PlantCare.Core.Api.csproj"
COPY Core_Service/PlantCare.Core.Api/ Core_Service/PlantCare.Core.Api/
COPY Core_Service/PlantCare.Core.Application/ Core_Service/PlantCare.Core.Application/
COPY Core_Service/PlantCare.Core.Domain/ Core_Service/PlantCare.Core.Domain/
COPY Core_Service/PlantCare.Core.Infrastructure/ Core_Service/PlantCare.Core.Infrastructure/
WORKDIR "/src/Core_Service/PlantCare.Core.Api"
RUN dotnet build "PlantCare.Core.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "PlantCare.Core.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PlantCare.Core.Api.dll"]
