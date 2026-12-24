# Build stage: restore and publish the API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/QuickBite.Api/QuickBite.Api.csproj src/QuickBite.Api/
RUN dotnet restore src/QuickBite.Api/QuickBite.Api.csproj
COPY src/QuickBite.Api/ src/QuickBite.Api/
RUN dotnet publish src/QuickBite.Api/QuickBite.Api.csproj -c Release -o /app/publish --no-restore

# Run stage: small runtime-only image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "QuickBite.Api.dll"]
