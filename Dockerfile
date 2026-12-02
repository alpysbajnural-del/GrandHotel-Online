# Public web deployment: Render > New Web Service > Docker
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY GrandHotel.csproj ./
RUN dotnet restore GrandHotel.csproj
COPY . ./
RUN dotnet publish GrandHotel.csproj --no-restore -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out ./
RUN mkdir -p /app/App_Data && chown -R app:app /app
USER app
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000
ENTRYPOINT ["dotnet","GrandHotel.dll"]
