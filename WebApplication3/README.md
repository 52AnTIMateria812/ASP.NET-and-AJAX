# WebApplication3 — магазин заказов

Учебный ASP.NET Core MVC и Web API проект с разделением на Domain, Application и Infrastructure. Данные хранятся в SQLite; при запуске создаются таблицы и добавляются демо-клиент и товары.

Для запуска нужен .NET 8 SDK.

## Запуск

Из корня репозитория:

```powershell
dotnet run --project .\WebApplication3\WebApplication3.csproj
```

Откройте адрес из консоли и выберите «Создать заказ». Демо-email клиента: `demo@example.com`.

## API

Каталог товаров с идентификаторами для создания заказа:

```http
GET /api/products
```

Создание заказа:

```http
POST /api/orders
Content-Type: application/json

{
  "customerEmail": "demo@example.com",
  "items": [
    { "productId": "ID_ИЗ_КАТАЛОГА", "quantity": 2 }
  ]
}
```

Остальные маршруты:

```text
GET  /api/orders/{id}
POST /api/orders/{id}/cancel
```

Некорректный запрос возвращает `400`, отсутствующий клиент или товар — `404`, недостаток остатка — `409`, заблокированный клиент — `403`.

## Слои проекта

- `Domain` — клиент, товар, заказ и правила домена.
- `Application` — сценарии создания, просмотра и отмены заказов; результат операций.
- `Infrastructure` — EF Core, SQLite, репозитории и конфигурация сущностей из JSON.
- `Api` — HTTP API заказов и каталога.
- `Web` — MVC-контроллеры и Razor views.

База `webapplication3.db` создаётся рядом с проектом и исключена из Git.
