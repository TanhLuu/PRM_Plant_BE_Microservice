FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:5004
EXPOSE 5004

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

COPY ["IAM_Service/PlantCare.IAM.Api/PlantCare.IAM.Api.csproj", "IAM_Service/PlantCare.IAM.Api/"]
COPY ["IAM_Service/PlantCare.IAM.Application/PlantCare.IAM.Application.csproj", "IAM_Service/PlantCare.IAM.Application/"]
COPY ["IAM_Service/PlantCare.IAM.Domain/PlantCare.IAM.Domain.csproj", "IAM_Service/PlantCare.IAM.Domain/"]
COPY ["IAM_Service/PlantCare.IAM.Infrastructure/PlantCare.IAM.Infrastructure.csproj", "IAM_Service/PlantCare.IAM.Infrastructure/"]
RUN dotnet restore "IAM_Service/PlantCare.IAM.Api/PlantCare.IAM.Api.csproj"
COPY IAM_Service/PlantCare.IAM.Api/ IAM_Service/PlantCare.IAM.Api/
COPY IAM_Service/PlantCare.IAM.Application/ IAM_Service/PlantCare.IAM.Application/
COPY IAM_Service/PlantCare.IAM.Domain/ IAM_Service/PlantCare.IAM.Domain/
COPY IAM_Service/PlantCare.IAM.Infrastructure/ IAM_Service/PlantCare.IAM.Infrastructure/
WORKDIR "/src/IAM_Service/PlantCare.IAM.Api"
RUN dotnet build "PlantCare.IAM.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "PlantCare.IAM.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PlantCare.IAM.Api.dll"]
