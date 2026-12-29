#See https://aka.ms/containerfastmode to understand how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["PokemonBasics.API/PokemonBasics.API.csproj", "PokemonBasics.API/"]
RUN dotnet restore "PokemonBasics.API/PokemonBasics.API.csproj"
COPY . .
WORKDIR "/src/PokemonBasics.API"
RUN dotnet build "PokemonBasics.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "PokemonBasics.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PokemonBasics.API.dll"]