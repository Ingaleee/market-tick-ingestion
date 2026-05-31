FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY NuGet.Config Directory.Build.props MarketData.slnx ./
COPY src/MarketData.Domain/MarketData.Domain.csproj src/MarketData.Domain/
COPY src/MarketData.Application/MarketData.Application.csproj src/MarketData.Application/
COPY src/MarketData.Infrastructure/MarketData.Infrastructure.csproj src/MarketData.Infrastructure/
COPY src/MarketData.Presentation.Api/MarketData.Presentation.Api.csproj src/MarketData.Presentation.Api/

RUN dotnet restore src/MarketData.Presentation.Api/MarketData.Presentation.Api.csproj --configfile NuGet.Config

COPY . .
RUN dotnet publish src/MarketData.Presentation.Api/MarketData.Presentation.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MarketData.Presentation.Api.dll"]
