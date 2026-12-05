# ProcentosStickersBot

Telegram-бот с динамическими стикерпаками: стикер показывает текущую цену бумаги,
изменение за год и график. Паки — МосБиржа (MOEX), криптовалюты (Binance) и S&P 500 (Alpaca).
Курсы валют к рублю — индикативные курсы Мосбиржи.
В часы торгов бот раз в `Schedule:Period` проверяет, идут ли торги,
перерисовывает стикеры и заменяет их в наборах. Пак выключается настройкой
`StickerPacks:<пак>:Enabled = false`.

Для S&P 500 хватает бесплатного тарифа Alpaca и ключей бумажного счёта: последняя цена берётся
по сделкам биржи IEX, история — по всем биржам с поправкой на сплиты.

## Структура

Решение .NET 10, все команды `dotnet` выполняются из `src`.

| Проект | Назначение |
|---|---|
| `ProcentosStickersBot.Domain` | Модели, расписание биржи и интерфейсы юз-кейсов |
| `ProcentosStickersBot.UseCases` | Юз-кейсы и порты (котировки, рендер стикера, наборы стикеров, чат) |
| `ProcentosStickersBot.UseCases.Infrastructure` | Адаптеры: котировки Мосбиржи, Binance и Alpaca, ScottPlot, Svg.Skia, Telegram; фабрики |
| `ProcentosStickersBot.Worker` | Хост: `Configuration.cs`, `CompositionRoot.cs`, фоновые сервисы, шаблон и картинки стикеров |

Граф зависимостей собирается явно в `CompositionRoot.cs` через статические фабрики с
именованными аргументами. `HttpClient` создаётся только через
`Infrastructure.Http.HttpClientFactory`, `DateTime` запрещён — см. `src/BannedSymbols.txt`.

## Сборка

```bash
cd src
dotnet build ProcentosStickersBot.slnx
```

Предупреждения компилятора и анализаторов (StyleCop, Sonar, CSharpGuidelines,
Sorry.Analyzers и др.) ломают сборку, поэтому зелёная сборка и есть линт.
Стиль задаёт `.editorconfig`.

## Запуск

Стикер рисуется из `StickerPack/template.svg` библиотекой Svg.Skia, шрифты Montserrat берутся
из `StickerPack/Fonts`: ни браузер, ни шрифты в системе не нужны.

Секреты — в `src/Apps/ProcentosStickersBot.Worker/appsettings.Development.json` (он в `.gitignore`
и `.dockerignore`, подхватывается при запуске в Development), в user secrets или в переменных окружения:

| Ключ | Что это |
|---|---|
| `TelegramBot:Token` | Токен бота |
| `TelegramBot:OwnerUserId` | Владелец наборов стикеров |
| `TelegramBot:ChatIds` | Чаты для сообщений об ошибках |
| `StickerPacks:<пак>:MainStickerId` | Стикер, который бот присылает при выборе пака |
| `Alpaca:KeyId`, `Alpaca:SecretKey` | Ключи рыночных данных Alpaca для пака S&P 500 |
| `TelegramProxy:*` | SOCKS5-прокси до Telegram (`UseProxy`, `Host`, `Port`, `UserName`, `Password`) |

```bash
cd src
dotnet run --project Apps/ProcentosStickersBot.Worker
```

## Docker

Образ собирается из корня репозитория, секреты передаются через `.env`
(переменные вида `TelegramBot__Token`):

```bash
docker compose up --build
```

GitHub Actions собирает образ на каждый PR и публикует его из `master` в
`ghcr.io/gagarinvy/procentosstickersbot` с тегами `latest` и `sha-<коммит>`. Если образ в реестре
приватный, на сервере нужен вход с личным токеном GitHub с правом `read:packages`.
Рядом с `docker-compose.yml` и `.env` на сервере:

```bash
echo "<токен>" | docker login ghcr.io -u gagarinvy --password-stdin
docker compose pull
docker compose up -d
```
