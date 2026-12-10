# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Kopieer csproj en restore dependencies
COPY ["CustomApp.Api.csproj", "./"]
RUN dotnet restore "CustomApp.Api.csproj"

# Kopieer de rest van de code en compileer
COPY . .
RUN dotnet publish "CustomApp.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "CustomApp.Api.dll"]