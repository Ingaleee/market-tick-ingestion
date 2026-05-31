# MarketData

Сервис для имитации сбора, обработки и сохранения биржевых тиков в реальном времени.


## Что умеет

- подключается к трем WebSocket-источникам параллельно;
- автоматически переподключается после обрыва соединения;
- приводит разные форматы сообщений к единой модели тика;
- отбрасывает дубли;
- пишет тики в PostgreSQL пачками;
- хранит нормализованные поля и исходный raw payload;
- показывает состояние источников, счетчики и глубину очередей;
- покрыт unit, concurrency и architecture tests.

## Как запустить

```bash
docker compose up --build
```

После запуска:

- API: `http://localhost:8080`
- состояние сервиса: `http://localhost:8080/health/live`
- состояние источников: `http://localhost:8080/health/ready`
- счетчики и очереди: `http://localhost:8080/stats`
- последние сохраненные тики: `http://localhost:8080/ticks/recent`

Mock WebSocket источники:

- `ws://localhost:7001/ws/binance`
- `ws://localhost:7001/ws/kraken`
- `ws://localhost:7001/ws/coinbase`

## Как проверить без Docker

```bash
dotnet restore MarketData.slnx --configfile NuGet.Config
dotnet build MarketData.slnx --no-restore
dotnet test MarketData.slnx --no-build
```

## Как идет поток данных

```text
WebSocket sources
  -> raw queue
  -> processing workers
  -> normalized tick queue
  -> batch writer
  -> PostgreSQL
```

Очереди ограничены по размеру, поэтому при проблемах с обработкой или базой сервис получает backpressure, а не раздувает память бесконечно.

## Почему так

Здесь хотел показать надежный in process pipeline - асинхронность, backpressure, cancellation, reconnect и batch insert

Дедупликация сделана в два слоя. Быстрый in memory sliding window убирает очевидные повторы до записи в БД, а unique index в PostgreSQL остается последней защитой от дублей

Mock exchange host добавлен специально, чтобы проверяющий мог воспроизвести real time сценарий одной командой и увидеть, как сервис переживает дубли и обрывы соединения

Architecture tests проверяют, что слои действительно не завязаны друг на друга неправильно.
