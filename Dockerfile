# Etapa 1: compilar con SDK de .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish ServiTec.Api/ServiTec.Api.csproj -c Release -o /app/publish

# Etapa 2: imagen ligera solo con runtime ASP.NET 10
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .

# Puerto literal 10000 requerido por Render (nunca ${PORT} en tiempo de build)
ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "ServiTec.Api.dll"]
