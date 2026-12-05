FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props ./
COPY src/StockTransfer.Domain/StockTransfer.Domain.csproj src/StockTransfer.Domain/
COPY src/StockTransfer.Application/StockTransfer.Application.csproj src/StockTransfer.Application/
COPY src/StockTransfer.Infrastructure/StockTransfer.Infrastructure.csproj src/StockTransfer.Infrastructure/
COPY src/StockTransfer.Api/StockTransfer.Api.csproj src/StockTransfer.Api/
RUN dotnet restore src/StockTransfer.Api/StockTransfer.Api.csproj

COPY src/ src/
RUN dotnet publish src/StockTransfer.Api/StockTransfer.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "StockTransfer.Api.dll"]
