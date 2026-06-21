FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["PlantCare.IAM.Api/PlantCare.IAM.Api.csproj", "PlantCare.IAM.Api/"]
COPY ["PlantCare.IAM.Application/PlantCare.IAM.Application.csproj", "PlantCare.IAM.Application/"]
COPY ["PlantCare.IAM.Domain/PlantCare.IAM.Domain.csproj", "PlantCare.IAM.Domain/"]
COPY ["../../Shared/PlantCare.Shared.Common/PlantCare.Shared.Common.csproj", "../../Shared/PlantCare.Shared.Common/"]
COPY ["../../Shared/PlantCare.Shared.Domain/PlantCare.Shared.Domain.csproj", "../../Shared/PlantCare.Shared.Domain/"]
RUN dotnet restore "PlantCare.IAM.Api/PlantCare.IAM.Api.csproj"
COPY . .
WORKDIR "/src/PlantCare.IAM.Api"
RUN dotnet build "PlantCare.IAM.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "PlantCare.IAM.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PlantCare.IAM.Api.dll"]
