FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /source
COPY Directory.Build.props global.json ./
COPY src src
RUN dotnet restore src/Workora.Api --locked-mode && dotnet publish src/Workora.Api -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS api
WORKDIR /app
COPY --from=build /out/ ./
USER $APP_UID
ENV ASPNETCORE_HTTPS_PORTS=8443 ASPNETCORE_HTTP_PORTS=""
EXPOSE 8443
ENTRYPOINT ["dotnet","Workora.Api.dll"]

FROM api AS combined
COPY --from=web / /app/wwwroot/

FROM api AS standalone
