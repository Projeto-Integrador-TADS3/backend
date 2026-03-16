# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar arquivo de projeto
COPY ["backend-tads3.csproj", "."]
RUN dotnet restore "backend-tads3.csproj"

# Copiar código-fonte
COPY . .

# Build da aplicação
RUN dotnet build "backend-tads3.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "backend-tads3.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Copiar aplicação publicada
COPY --from=publish /app/publish .

# Expor porta
EXPOSE 80

# Entry point
ENTRYPOINT ["dotnet", "backend-tads3.dll"]
