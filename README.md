# Информационная система «Продажа билетов»

Информационная система для продажи железнодорожных билетов на **ASP.NET MVC (.NET 10)**, **GraphQL (HotChocolate 15)** и клиент **Blazor WebAssembly** (`TicketSales.Blazor`) с использованием **Entity Framework Core**.

Помимо MVC-интерфейса есть изолированный клиент на **Blazor WebAssembly**, который общается с сервером исключительно через GraphQL (HTTP-запросы, мутации и WebSocket-подписки).

Учёт данных:
- **Поезда** — номер, название, маршрут (откуда/куда), время отправления и прибытия;
- **Вагоны** — принадлежность поезду, номер вагона, тип (`СВ`, `Купе`, `Плацкарт`);
- **Билеты / места** — поезд, вагон, номер места, цена, дата продажи, ссылки на пассажира и продавца (свободное место — это билет с `PassengerId = null`);
- **Пассажиры** — ФИО, дата рождения, паспорт, пол, телефон, email, адрес;
- **Продавцы билетов** — ФИО, табельный номер, должность, телефон, email (используются при продаже и в аналитике выручки).

## Системные требования (для запуска на любом ПК)

- **.NET 10 SDK** (любой актуальный релиз ветки 10.0; файл `global.json` настроен на `rollForward: latestFeature`, поэтому подойдут и более новые версии SDK 10.x). Скачать: https://dotnet.microsoft.com/download/dotnet/10.0
- Доступ в интернет при **первом** запуске/сборке — NuGet автоматически скачает пакеты с `https://api.nuget.org/v3/index.json` (источник закреплён в корневом `NuGet.Config`).
- **PostgreSQL не требуется** для стандартного запуска — база InMemory работает на Windows, Linux и macOS.
- Жёстких путей (`C:\...`), IP-адресов и внешних серверов в коде нет; можно распаковать папку в любое место (например, `D:\Projects\...` или `/home/user/...`).

Проверить установку SDK: `dotnet --version` (должна выводиться версия `10.0.x`).

## Запуск

### Вариант 1 — из Visual Studio
1. Открыть `GraphQL.slnx` (или проект `GraphQL/GraphQL.csproj`).
2. Выбрать профиль `http` и нажать **F5** / **Ctrl+F5**.
3. Откроется главная страница MVC: `http://localhost:5070/`.

### Вариант 2 — из терминала
```bash
dotnet run --project GraphQL/GraphQL.csproj
```
Если профили запуска не используются, можно указать адрес явно:
```bash
dotnet run --project GraphQL/GraphQL.csproj --urls http://localhost:5070
```

После запуска доступны:
- **MVC-интерфейс и 10 сервисов**: http://localhost:5070/
- **GraphQL IDE (интерактивная консоль)**: http://localhost:5070/graphql
- Адрес GraphQL в стиле примера преподавателя: http://localhost:5070/graphgl (тоже рабочий)
- **Swagger (REST API)**: http://localhost:5070/swagger

## Клиент Blazor WebAssembly (`TicketSales.Blazor`)

Изолированное клиентское приложение **Blazor WebAssembly** (`net10.0`) в проекте `TicketSales.Blazor/`. Серверная часть (`GraphQL`) уже включает CORS-политику для любого источника, поэтому клиент работает отдельно на порту `5075` и обращается к GraphQL-серверу напрямую из браузера.

### Запуск клиента (два терминала)
Терминал 1 — GraphQL/MVC сервер:
```bash
dotnet run --project GraphQL/GraphQL.csproj --urls http://localhost:5070
```

Терминал 2 — Blazor WebAssembly клиент:
```bash
dotnet run --project TicketSales.Blazor/TicketSales.Blazor.csproj --urls http://localhost:5075
```
Или из Visual Studio: запустить `TicketSales.Blazor` совместно с `GraphQL` (профиль `http` у каждого проекта). Профиль `http` клиента уже настроен на `http://localhost:5075`.

После запуска:
- **Blazor клиент**: http://localhost:5075/
- **GraphQL сервер**: http://localhost:5070/graphql (должен быть запущен!)

Адрес GraphQL-сервера хранится в файле `TicketSales.Blazor/wwwroot/appsettings.json` (параметр `GraphQlUrl`), WebSocket-адрес для подписок вычисляется из него автоматически (`ws://…/graphql`).

### Что реализовано в Blazor клиенте
- **Все 10 сервисов задания** через типизированные GraphQL-запросы с переменными (`allTrains`, `trainPassengers`, `freeSeats`, `passengerMovementReport`, `soldTicketsCostByPeriod`, `soldTicketsCostByTrain`, `unsoldTicketsCostByTrain`, `passengerBySeat`, `carriagePassengers`, `freeSeatsByPriceRange`);
- **Касса** (`/cashier`): выбор поезда, свободного вагона и места, выбор пассажира и продавца, покупка (`sellTicket`), возврат по `ticketId` (`refundTicket`), история операций сессии;
- **Покупка прямо из таблиц** свободных мест (сервисы 3, 7, 10) через модальное окно и кнопки возврата в таблицах проданных билетов (сервисы 2, 5, 6, 9);
- **Справочник пассажиров** (`/passengers`): просмотр (`allPassengers`), поиск и регистрация нового пассажира (`createPassenger`);
- **Подписки GraphQL по WebSocket** (`graphql-transport-ws`, `ClientWebSocket` без сторонних библиотек): подписки `onTicketSold` и `onTicketRefunded`, автоматическое переподключение, всплывающие уведомления в правом нижнем углу и страница «Живые события» (`/live`) с тестовыми кнопками продажи/возврата. События приходят в реальном времени при продаже из любого интерфейса (Blazor, MVC, Swagger или GraphQL IDE);
- **Инспектор GraphQL** на каждой странице сервисов: показывает фактически отправленный запрос, JSON-переменные и ответ сервера с кнопкой копирования.

Архитектура клиента:
- `Services/GraphQlClient.cs` — HTTP-клиент GraphQL (`PostAsJsonAsync`), разбор поля `errors` и инспектор последнего запроса;
- `Services/TicketSalesService.cs` — все GraphQL-документы и кэш справочников для выпадающих списков;
- `Services/TicketSubscriptionService.cs` — WebSocket-подписки `graphql-transport-ws` с переподключением;
- `Pages/` — страницы 10 сервисов, кассы, пассажиров и живых событий; `Components/` — модальная покупка, карточка пассажира, кнопка возврата, инспектор запросов.

## База данных

По умолчанию в `GraphQL/appsettings.json` указано:
```json
"DatabaseProvider": "InMemory"
```
Благодаря этому проект запускается **сразу, без установки PostgreSQL**, и автоматически заполняется демонстрационными данными:
- 4 поезда (`Id` от `1` до `4`);
- 14 вагонов и более 450 мест;
- 30 пассажиров (`Id` от `1` до `30`);
- 5 продавцов (`Id` от `1` до `5`);
- часть билетов уже продана (даты продаж распределены за последние 28 дней), часть мест свободна.

Гарантированные контрольные значения для демонстрации:
- **Сервис 8 (занятое место)**: поезд `1`, вагон `1`, место `1` — билет продан;
- **Свободное место для покупки**: поезд `1`, вагон `1`, место `2` — билет не продан;
- **Пассажир с несколькими поездками**: `passengerId = 1`.

При перезапуске приложения база InMemory создаётся и заполняется заново.

Для работы с **PostgreSQL** замените в `appsettings.json` (или через переменные окружения):
```json
"DatabaseProvider": "PostgreSQL",
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=TicketSales;Username=postgres;Password=postgres"
}
```
Структура БД и таблицы создаются автоматически через `Database.EnsureCreated()` и сидер.

## Соответствие 10 сервисов интерфейсам

| № | Сервис (задание) | GraphQL Query | ASP.NET MVC | REST API (Swagger) |
|---|---|---|---|---|
| 1 | Список всех поездов | `allTrains` | `/Tickets/Trains` | `GET /api/tickets/trains` |
| 2 | Все пассажиры заданного поезда с персональными данными | `trainPassengers(trainId)` | `/Tickets/TrainPassengers?trainId=1` | `GET /api/tickets/trains/1/passengers` |
| 3 | Список свободных мест для заданного поезда | `freeSeats(trainId)` | `/Tickets/FreeSeats?trainId=1` | `GET /api/tickets/trains/1/free-seats` |
| 4 | Справка по пассажиру обо всех его передвижениях | `passengerMovementReport(passengerId)` | `/Tickets/PassengerReport?passengerId=1` | `GET /api/tickets/passengers/1/movements` |
| 5 | Стоимость всех проданных билетов за период времени | `soldTicketsCostByPeriod(from, to)` | `/Tickets/PeriodSales` | `GET /api/tickets/sales/by-period?from=...&to=...` |
| 6 | Стоимость всех проданных билетов на заданный поезд | `soldTicketsCostByTrain(trainId)` | `/Tickets/TrainSoldSales?trainId=1` | `GET /api/tickets/trains/1/sold-cost` |
| 7 | Стоимость всех непроданных билетов на заданный поезд | `unsoldTicketsCostByTrain(trainId)` | `/Tickets/TrainUnsoldSales?trainId=1` | `GET /api/tickets/trains/1/unsold-cost` |
| 8 | Справка о пассажире, купившем билет на заданное место | `passengerBySeat(trainId, carriageNumber, seatNumber)` | `/Tickets/SeatPassenger?trainId=1&carriageNumber=1&seatNumber=1` | `GET /api/tickets/trains/1/carriages/1/seats/1/passenger` |
| 9 | Все пассажиры заданного вагона со всеми персональными данными | `carriagePassengers(trainId, carriageNumber)` | `/Tickets/CarriagePassengers?trainId=1&carriageNumber=1` | `GET /api/tickets/trains/1/carriages/1/passengers` |
| 10 | Свободные места в поезде в интервале цен | `freeSeatsByPriceRange(trainId, minPrice, maxPrice)` | `/Tickets/PriceRangeSeats?trainId=1&minPrice=5000&maxPrice=6500` | `GET /api/tickets/trains/1/free-seats-by-price?minPrice=5000&maxPrice=6500` |

Параметры `from` и `to` передаются в формате ISO 8601 (`DateTime`). Верхняя и нижняя границы интервала включаются в расчёт. Даты продаж хранятся в UTC.

## Готовый запрос GraphQL для всех 10 сервисов

Вставьте в GraphQL IDE (`/graphql`) и нажмите **Run**:

```graphql
query AllTicketServices {
  # 1. Все поезда
  allTrains {
    id number name routeFrom routeTo departureTime arrivalTime
    totalSeats soldSeats freeSeats
  }

  # 2. Все пассажиры заданного поезда с персональными данными
  trainPassengers(trainId: 1) {
    ticketsCount
    personalData { id fullName dateOfBirth passport gender phone email address }
    tickets { ticketId carriageNumber seatNumber price soldAt sellerFullName }
  }

  # 3. Свободные места для заданного поезда
  freeSeats(trainId: 1) {
    ticketId carriageNumber carriageType seatNumber price
  }

  # 4. Справка по пассажиру о его передвижениях
  passengerMovementReport(passengerId: 1) {
    passenger { id fullName dateOfBirth passport phone email address }
    totalMovements totalSpent
    movements {
      ticketId trainNumber trainName routeFrom routeTo
      departureTime arrivalTime carriageNumber seatNumber price soldAt sellerFullName
    }
  }

  # 5. Стоимость проданных билетов за период (расширьте даты при необходимости)
  soldTicketsCostByPeriod(from: "2020-01-01T00:00:00Z", to: "2030-01-01T00:00:00Z") {
    from to soldTicketsCount totalCost
    bySellers { sellerId sellerFullName ticketsSold totalCost }
    tickets { ticketId trainNumber carriageNumber seatNumber price soldAt passengerFullName sellerFullName }
  }

  # 6. Стоимость проданных билетов на заданный поезд
  soldTicketsCostByTrain(trainId: 1) {
    trainNumber ticketStatus ticketsCount totalCost
    tickets { ticketId carriageNumber seatNumber price passengerFullName soldAt }
  }

  # 7. Стоимость непроданных билетов на заданный поезд
  unsoldTicketsCostByTrain(trainId: 1) {
    trainNumber ticketStatus ticketsCount totalCost
    tickets { ticketId carriageNumber carriageType seatNumber price }
  }

  # 8. Справка о пассажире, купившем билет на заданное место (вагон 1, место 1 занято)
  passengerBySeat(trainId: 1, carriageNumber: 1, seatNumber: 1) {
    trainNumber trainName carriageNumber seatNumber price soldAt sellerFullName
    passenger { id fullName dateOfBirth passport gender phone email address }
  }

  # 9. Все пассажиры заданного вагона с персональными данными
  carriagePassengers(trainId: 1, carriageNumber: 1) {
    trainNumber carriageNumber carriageType totalSeats soldSeats
    passengers {
      seatNumber price soldAt sellerFullName
      passenger { id fullName dateOfBirth passport gender phone email address }
    }
  }

  # 10. Свободные места в заданном интервале цен
  freeSeatsByPriceRange(trainId: 1, minPrice: 5000, maxPrice: 6500) {
    ticketId carriageNumber carriageType seatNumber price
  }
}
```

Для актуальных дат периода можно также взять даты продаж из поля `soldAt` или использовать диапазон от `now - 30 дней` до `now + 1 день`.

### Дополнительные запросы (справочники и изменение данных)

Вспомогательные списки для выбора ID:
```graphql
{
  allPassengers { id fullName passport }
  allSellers { id fullName personnelNumber position }
}
```

Покупка билета (в демо-данных поезд `1`, вагон `1`, место `2` свободны):
```graphql
mutation {
  sellTicket(trainId: 1, carriageNumber: 1, seatNumber: 2, passengerId: 2, sellerId: 1) {
    ticketId message passengerFullName sellerFullName price soldAt
  }
}
```
После этого `passengerBySeat(trainId: 1, carriageNumber: 1, seatNumber: 2)` вернёт данные купившего пассажира, а место исчезнет из `freeSeats`.

Возврат билета по его `ticketId`:
```graphql
mutation {
  refundTicket(ticketId: 1) {
    ticketId message
  }
}
```

Создание нового пассажира:
```graphql
mutation {
  createPassenger(
    fullName: "Тестов Тест Тестович"
    dateOfBirth: "1995-05-20T00:00:00Z"
    passport: "2199 123456"
    gender: "Мужской"
    phone: "+7 999 123-45-67"
    email: "test@example.com"
    address: "г. Калининград, ул. Мира, д. 1"
  ) { id fullName passport }
}
```

Подписки (по принципу примера преподавателя, с `AddInMemorySubscriptions`):
```graphql
subscription {
  onTicketSold { ticketId trainNumber carriageNumber seatNumber passengerFullName message }
}
```

## Структура проекта

- `GraphQL/DataAccess/Entity/` — сущности EF Core (`Train`, `Carriage`, `Ticket`, `Passenger`, `Seller`, `AppDbContext`);
- `GraphQL/DataAccess/DAO/TicketSalesRepository.cs` — единый слой бизнес-логики со всеми 10 сервисами, продажей, возвратом и созданием пассажира;
- `GraphQL/DataAccess/Data/` — GraphQL `Query`, `Mutation`, `Subscription` и `DataSeeder`;
- `GraphQL/Controllers/TicketsController.cs` — ASP.NET MVC-контроллер (страницы Razor всех 10 сервисов + формы покупки/возврата);
- `GraphQL/Controllers/TicketSalesApiController.cs` — REST API-контроллер для Swagger;
- `GraphQL/Views/` — Razor-представления;
- `TicketSales.Blazor/` — отдельный клиент на **Blazor WebAssembly**, работающий с сервером по GraphQL (`Services/`, `Pages/`, `Components/`);
- `scripts/verify_app.py` — скрипт автоматической проверки всех сервисов на запущенном приложении (Python 3, стандартная библиотека).
