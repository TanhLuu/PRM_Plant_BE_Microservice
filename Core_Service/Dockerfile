FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["PlantCare.Core.Api/PlantCare.Core.Api.csproj", "PlantCare.Core.Api/"]
COPY ["PlantCare.Core.Application/PlantCare.Core.Application.csproj", "PlantCare.Core.Application/"]
COPY ["PlantCare.Core.Domain/PlantCare.Core.Domain.csproj", "PlantCare.Core.Domain/"]
COPY ["../../Shared/PlantCare.Shared.Common/PlantCare.Shared.Common.csproj", "../../Shared/PlantCare.Shared.Common/"]
COPY ["../../Shared/PlantCare.Shared.Domain/PlantCare.Shared.Domain.csproj", "../../Shared/PlantCare.Shared.Domain/"]
RUN dotnet restore "PlantCare.Core.Api/PlantCare.Core.Api.csproj"
COPY . .
WORKDIR "/src/PlantCare.Core.Api"
RUN dotnet build "PlantCare.Core.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "PlantCare.Core.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PlantCare.Core.Api.dll"]
