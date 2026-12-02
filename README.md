# ProcentosStickersBot

Telegram-бот с динамическими стикерпаками: стикер показывает текущую цену бумаги,
изменение за год и график. Паки — МосБиржа (MOEX), криптовалюты (Binance) и S&P 500 (Alpaca,
пак выключен, пока нет ключей). Курсы валют к рублю — индикативные курсы Мосбиржи.
В часы торгов бот раз в `Schedule:Period` проверяет, идут ли торги,
перерисовывает стикеры и заменяет их в наборах.

## Структура

Решение .NET 10, все команды `dotnet` выполняются из `src`.

| Проект | Назначение |
|---|---|
| `ProcentosStickersBot.Domain` | Модели, расписание биржи и интерфейсы юз-кейсов |
| `ProcentosStickersBot.UseCases` | Юз-кейсы и порты (котировки, рендер стикера, наборы стикеров, чат) |
| `ProcentosStickersBot.UseCases.Infrastructure` | Адаптеры: котировки Мосбиржи, Binance и Alpaca, ScottPlot, Selenium + SkiaSharp, Telegram; фабрики |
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

Нужен установленный Google Chrome: стикер рисуется из `StickerPack/template.svg`
скриншотом браузера. Chromedriver подберёт Selenium Manager, либо укажите каталог с ним
в `Browser:DriverDirectory`. Шрифты Montserrat из `StickerPack/Fonts` должны быть
установлены в системе.

Секреты — в `src/Apps/ProcentosStickersBot.Worker/appsettings.Development.json` (он в `.gitignore`
и `.dockerignore`, подхватывается при запуске в Development), в user secrets или в переменных окружения:

| Ключ | Что это |
|---|---|
| `TelegramBot:Token` | Токен бота |
| `TelegramBot:OwnerUserId` | Владелец наборов стикеров |
| `TelegramBot:ChatIds` | Чаты для сообщений об ошибках |
| `StickerPacks:<пак>:MainStickerId` | Стикер, который бот присылает при выборе пака |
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

Образ — `linux/amd64`: Google Chrome под другие архитектуры не выпускается.
