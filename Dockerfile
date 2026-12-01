FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY thomasmack.dev.csproj ./
RUN dotnet restore thomasmack.dev.csproj

COPY . .
RUN dotnet publish thomasmack.dev.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

COPY --from=build /app ./

ENV ASPNETCORE_HTTP_PORTS="8080;9091" \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080 9091

# The .NET 8+ base images ship a non-root "app" user (uid 1654, $APP_UID).
USER $APP_UID

ENTRYPOINT ["dotnet", "thomasmack.dev.dll"]
