FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY NuGet.Config Directory.Build.props MarketData.slnx ./
COPY src/MarketData.MockExchangeHost/MarketData.MockExchangeHost.csproj src/MarketData.MockExchangeHost/

RUN dotnet restore src/MarketData.MockExchangeHost/MarketData.MockExchangeHost.csproj --configfile NuGet.Config

COPY . .
RUN dotnet publish src/MarketData.MockExchangeHost/MarketData.MockExchangeHost.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MarketData.MockExchangeHost.dll"]
