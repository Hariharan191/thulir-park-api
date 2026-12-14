# Build from the repository root:  docker build -t thulir-park-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/ThulirPark.Api/ThulirPark.Api.csproj src/ThulirPark.Api/
RUN dotnet restore src/ThulirPark.Api/ThulirPark.Api.csproj
COPY src/ src/
RUN dotnet publish src/ThulirPark.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The Excel workbook lives here. Mount a volume so data survives restarts:
#   docker run -v thulir-data:/app/data ...
RUN mkdir -p /app/data && chown -R $APP_UID /app/data
VOLUME /app/data
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "ThulirPark.Api.dll"]
