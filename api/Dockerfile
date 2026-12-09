# Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY FunBox.Api/FunBox.Api.csproj FunBox.Api/packages.lock.json FunBox.Api/
RUN dotnet restore FunBox.Api/FunBox.Api.csproj --locked-mode
COPY FunBox.Api/ FunBox.Api/
RUN dotnet publish FunBox.Api/FunBox.Api.csproj -c Release -o /app --no-restore

# Run (Debian image ships ICU, needed for Turkish-culture username matching)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV PORT=10000
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "FunBox.Api.dll"]
