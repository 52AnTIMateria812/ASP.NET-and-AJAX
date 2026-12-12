# HW6 — OpenAPI-документация

Минимальный REST API каталога магазина на ASP.NET Core .NET 8. Проект демонстрирует OpenAPI-спецификацию, метаданные API, Swagger UI и типизированное описание маршрутов.

## Метаданные документации

- **Title:** Shop Management API
- **Version:** 1.0.0
- **Description:** API для управления каталогом товаров интернет-магазина.
- **Contact:** Shop API Support (`support@shop-api.example`)
- **License:** MIT

## Запуск

Требуется .NET 8 SDK. Из папки `hw6`:

```powershell
dotnet run --urls http://localhost:5086
```

Swagger UI: <http://localhost:5086/swagger>

OpenAPI JSON: <http://localhost:5086/swagger/v1/swagger.json>

## Маршруты

| Метод | Путь | Назначение |
| --- | --- | --- |
| `GET` | `/api/products` | Получить список товаров |
| `GET` | `/api/products/{id}` | Получить товар по ID |
| `POST` | `/api/products` | Добавить товар с проверкой входных данных |

Примеры демонстрационных товаров:

- Клавиатура — 4500, остаток 10.
- Мышь — 2500, остаток 20.
- Монитор — 25000, остаток 5.

## Проверка API

Проверить OpenAPI-документ и список товаров:

```powershell
curl.exe -i http://localhost:5086/swagger/v1/swagger.json
curl.exe -i http://localhost:5086/api/products
```

Получить товар по ID:

```powershell
curl.exe -i http://localhost:5086/api/products/11111111-1111-1111-1111-111111111111
```

Добавить товар из PowerShell:

```powershell
$requestBody = @{
  name = 'Веб-камера'
  price = 6500
  stock = 8
} | ConvertTo-Json

Invoke-RestMethod -Method Post -Uri 'http://localhost:5086/api/products' `
  -ContentType 'application/json; charset=utf-8' `
  -Body $requestBody
```

Пустое название, неположительная цена или отрицательный остаток вернут `400 Bad Request` с деталями валидации.

## Скриншоты

- [`01-swagger-ui.png`](docs/screenshots/01-swagger-ui.png) — Swagger UI с метаданными и описанием маршрутов.
- [`02-openapi-json.png`](docs/screenshots/02-openapi-json.png) — сгенерированный OpenAPI-документ.
- [`03-products-in-swagger.png`](docs/screenshots/03-products-in-swagger.png) — ответ каталога, полученный через Swagger UI.
