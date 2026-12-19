FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Qyntra.API/Qyntra.API.csproj", "Qyntra.API/"]
COPY ["Qyntra.Application/Qyntra.Application.csproj", "Qyntra.Application/"]
COPY ["Qyntra.Domain/Qyntra.Domain.csproj", "Qyntra.Domain/"]
COPY ["Qyntra.Infrastructure/Qyntra.Infrastructure.csproj", "Qyntra.Infrastructure/"]
RUN dotnet restore "Qyntra.API/Qyntra.API.csproj"

COPY . .
WORKDIR "/src/Qyntra.API"
RUN dotnet publish "Qyntra.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} dotnet Qyntra.API.dll"]
