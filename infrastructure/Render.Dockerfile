FROM node:24.22.3-bookworm-slim AS ui
WORKDIR /ui
COPY workora-web/package*.json ./
RUN npm ci
COPY workora-web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS api
WORKDIR /api
COPY workora-api/Directory.Build.props workora-api/global.json ./
COPY workora-api/src/ src/
RUN dotnet restore src/Workora.Api --locked-mode && dotnet publish src/Workora.Api -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=api /out/ ./
COPY --from=ui /ui/dist/ wwwroot/
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
ENTRYPOINT ["dotnet","Workora.Api.dll"]
