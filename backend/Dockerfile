# Optional: run the whole app (API + React) in a container.  Build from the repo root:
#   docker build -f backend/Dockerfile -t event-management .
FROM node:22-alpine AS web
WORKDIR /web
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/EventManagement.API/EventManagement.API.csproj EventManagement.API/
RUN dotnet restore EventManagement.API/EventManagement.API.csproj
COPY backend/EventManagement.API/ EventManagement.API/
COPY --from=web /web/dist EventManagement.API/wwwroot/
RUN dotnet publish EventManagement.API/EventManagement.API.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EventManagement.API.dll"]
