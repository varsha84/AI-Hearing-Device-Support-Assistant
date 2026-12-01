# Build the .NET 8 API
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY HearingAssistant.API/ HearingAssistant.API/
RUN dotnet publish HearingAssistant.API/HearingAssistant.API.csproj -c Release -o /app

# Run it
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
# Listen on all addresses (appsettings.json says localhost only, this overrides it)
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "HearingAssistant.API.dll"]
