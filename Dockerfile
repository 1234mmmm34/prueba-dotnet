FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY src/MaintenanceApi/MaintenanceApi.csproj src/MaintenanceApi/
RUN dotnet restore src/MaintenanceApi/MaintenanceApi.csproj

COPY src/MaintenanceApi/ src/MaintenanceApi/
RUN dotnet publish src/MaintenanceApi/MaintenanceApi.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "MaintenanceApi.dll"]
