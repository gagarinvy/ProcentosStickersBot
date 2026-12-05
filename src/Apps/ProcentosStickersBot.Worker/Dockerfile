# Контекст сборки — корень репозитория: docker build -f src/Apps/ProcentosStickersBot.Worker/Dockerfile .
# Стикер рисует Svg.Skia, шрифты берутся из StickerPack/Fonts: браузер и системные шрифты не нужны
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY ["nuget.config", ".editorconfig", "./"]
COPY ["src/global.json", "src/Directory.Build.props", "src/Directory.Packages.props", "src/BannedSymbols.txt", "src/"]
COPY ["src/Libs/ProcentosStickersBot.Domain/ProcentosStickersBot.Domain.csproj", "src/Libs/ProcentosStickersBot.Domain/"]
COPY ["src/Libs/ProcentosStickersBot.UseCases/ProcentosStickersBot.UseCases.csproj", "src/Libs/ProcentosStickersBot.UseCases/"]
COPY ["src/Libs/ProcentosStickersBot.UseCases.Infrastructure/ProcentosStickersBot.UseCases.Infrastructure.csproj", "src/Libs/ProcentosStickersBot.UseCases.Infrastructure/"]
COPY ["src/Apps/ProcentosStickersBot.Worker/ProcentosStickersBot.Worker.csproj", "src/Apps/ProcentosStickersBot.Worker/"]
RUN dotnet restore "src/Apps/ProcentosStickersBot.Worker/ProcentosStickersBot.Worker.csproj"
COPY src src
RUN dotnet publish "src/Apps/ProcentosStickersBot.Worker/ProcentosStickersBot.Worker.csproj" -c Release -o /app/publish -p:UseAppHost=false --no-restore

FROM base AS final
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ProcentosStickersBot.Worker.dll"]
