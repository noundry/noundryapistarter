FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy NuGet configuration first for layer caching
COPY nuget.config ./
COPY Directory.Build.props ./

# Copy project files and restore
COPY src/NoundryAPIStarter.Core/NoundryAPIStarter.Core.csproj src/NoundryAPIStarter.Core/
COPY src/NoundryAPIStarter.Api/NoundryAPIStarter.Api.csproj src/NoundryAPIStarter.Api/
RUN dotnet restore src/NoundryAPIStarter.Api/NoundryAPIStarter.Api.csproj

# Copy source and publish
COPY src/ src/
RUN dotnet publish src/NoundryAPIStarter.Api/NoundryAPIStarter.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .

USER app
ENTRYPOINT ["dotnet", "NoundryAPIStarter.Api.dll"]
