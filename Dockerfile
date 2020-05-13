FROM mcr.microsoft.com/dotnet/core/sdk:3.1 AS build-env
WORKDIR /app

# Copy everything else and build
COPY . ./
RUN dotnet restore ProcentosStickersBot/ProcentosStickersBot.csproj
RUN dotnet publish ProcentosStickersBot/ProcentosStickersBot.csproj -c Release -o out

# Build runtime image
FROM mcr.microsoft.com/dotnet/core/runtime:3.1

# Install fontconfig & chrome & libgdiplus 
RUN apt-get update && apt-get install -y \
fontconfig \
libgdiplus \
apt-transport-https \
ca-certificates \
curl \
gnupg \
hicolor-icon-theme \
libcanberra-gtk* \
libgl1-mesa-dri \
libgl1-mesa-glx \
libpango1.0-0 \
libpulse0 \
libv4l-0 \
fonts-symbola \
--no-install-recommends \
&& curl -sSL https://dl.google.com/linux/linux_signing_key.pub | apt-key add - \
&& echo "deb [arch=amd64] https://dl.google.com/linux/chrome/deb/ stable main" > /etc/apt/sources.list.d/google.list \
&& apt-get update && apt-get install -y \
google-chrome-stable \
--no-install-recommends \
&& apt-get purge --auto-remove -y curl \
&& rm -rf /var/lib/apt/lists/*

# Copy local fonts in an indexable place
COPY ProcentosStickersBot/StickerPack/Fonts/*.ttf /usr/local/share/fonts/
# Update font cache
RUN fc-cache -f -v

RUN chmod a+x /app/BrowserDriver/chromedriver

WORKDIR /app
COPY --from=build-env /app/out .
EXPOSE 80
ENTRYPOINT ["dotnet", "ProcentosStickersBot.dll"]
