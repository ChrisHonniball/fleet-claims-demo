# One image serves both the API and the built Angular app, so there is a single process and URL.

# 1. Build the Angular app
FROM node:24-alpine AS client
WORKDIR /client
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npx ng build

# 2. Publish the ASP.NET Core API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY src/FleetClaims.Api/FleetClaims.Api.csproj src/FleetClaims.Api/
RUN dotnet restore src/FleetClaims.Api
COPY src/FleetClaims.Api src/FleetClaims.Api
RUN dotnet publish src/FleetClaims.Api -c Release -o /out --no-restore

# 3. Runtime image: the API plus the compiled UI in wwwroot
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /out ./
COPY --from=client /client/dist/client/browser ./wwwroot
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "FleetClaims.Api.dll"]
