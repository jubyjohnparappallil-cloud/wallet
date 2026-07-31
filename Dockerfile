FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy project file and restore
COPY src/MiniWallet/MiniWallet.csproj src/MiniWallet/
RUN dotnet restore src/MiniWallet/MiniWallet.csproj

# Copy everything and build
COPY . .
RUN dotnet publish src/MiniWallet/MiniWallet.csproj -c Release -o /app/publish

# Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .

# Railway/Render sets PORT env variable
ENV ASPNETCORE_URLS=http://+:${PORT:-5000}
EXPOSE 5000

ENTRYPOINT ["dotnet", "MiniWallet.dll"]
