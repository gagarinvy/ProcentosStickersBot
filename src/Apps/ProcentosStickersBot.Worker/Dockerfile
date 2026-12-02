# Контекст сборки — корень репозитория: docker build -f src/Apps/ProcentosStickersBot.Worker/Dockerfile .
# Google Chrome выпускается только под amd64, поэтому и образ amd64
FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/runtime:10.0 AS base

RUN apt-get update \
    && apt-get install -y --no-install-recommends ca-certificates curl gnupg unzip fontconfig fonts-symbola \
    && curl -fsSL https://dl.google.com/linux/linux_signing_key.pub | gpg --dearmor -o /usr/share/keyrings/google-chrome.gpg \
    && echo "deb [arch=amd64 signed-by=/usr/share/keyrings/google-chrome.gpg] https://dl.google.com/linux/chrome/deb/ stable main" > /etc/apt/sources.list.d/google-chrome.list \
    && apt-get update \
    && apt-get install -y --no-install-recommends google-chrome-stable \
    && CHROME_VERSION=$(google-chrome --version | grep -oE '[0-9]+(\.[0-9]+){3}') \
    && curl -fsSL -o /tmp/chromedriver.zip "https://storage.googleapis.com/chrome-for-testing-public/${CHROME_VERSION}/linux64/chromedriver-linux64.zip" \
    && unzip -j /tmp/chromedriver.zip chromedriver-linux64/chromedriver -d /usr/local/bin \
    && rm /tmp/chromedriver.zip \
    && apt-get purge --auto-remove -y curl gnupg unzip \
    && rm -rf /var/lib/apt/lists/*

# Шрифты шаблона стикера ставятся в систему: svg рисует Chrome
COPY ["src/Apps/ProcentosStickersBot.Worker/StickerPack/Fonts/*.ttf", "/usr/local/share/fonts/"]
RUN fc-cache -f

ENV Browser__DriverDirectory=/usr/local/bin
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
