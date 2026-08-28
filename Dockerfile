FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/PQRSPlatform.Domain/PQRSPlatform.Domain.csproj src/PQRSPlatform.Domain/
COPY src/PQRSPlatform.Application/PQRSPlatform.Application.csproj src/PQRSPlatform.Application/
COPY src/PQRSPlatform.Infrastructure/PQRSPlatform.Infrastructure.csproj src/PQRSPlatform.Infrastructure/
COPY src/PQRSPlatform.API/PQRSPlatform.API.csproj src/PQRSPlatform.API/
RUN dotnet restore src/PQRSPlatform.API/PQRSPlatform.API.csproj

COPY src/PQRSPlatform.Domain/ src/PQRSPlatform.Domain/
COPY src/PQRSPlatform.Application/ src/PQRSPlatform.Application/
COPY src/PQRSPlatform.Infrastructure/ src/PQRSPlatform.Infrastructure/
COPY src/PQRSPlatform.API/ src/PQRSPlatform.API/

WORKDIR /src/src/PQRSPlatform.API
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 5000

ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PQRSPlatform.API.dll"]
