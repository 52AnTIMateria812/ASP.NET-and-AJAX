# HW4 — магазин, MVC и REST API

Учебный ASP.NET Core проект на .NET 8. Содержит MVC-страницу каталога и оформления заказа, JSON API товаров и заказов, SQLite-хранилище и разделение на Domain, Application, Infrastructure, Api и Web.

## Запуск

Требуется .NET 8 SDK. Из папки `hw4` выполните:

```powershell
dotnet run --urls http://localhost:5003
```

При первом запуске база `shop.db` создаётся рядом с проектом и заполняется примерами товаров. Страница магазина: <http://localhost:5003>.

## MVC

- `/` — каталог товаров.
- `/Orders/Create` — форма заказа с серверной и клиентской валидацией.
- `/Orders/Details/{id}` — подтверждение и состав оформленного заказа.

## REST API

| Метод и путь | Назначение |
| --- | --- |
| `GET /api/products?page=1&pageSize=20` | Список товаров с пагинацией |
| `GET /api/products/{id}` | Товар и его `ETag`; поддерживает `If-None-Match` |
| `GET /api/products/by-ids?ids={guid},{guid}` | Поиск по списку ID через CSV model binder |
| `POST /api/products` | Создание товара; требует `Idempotency-Key` |
| `PUT /api/products/{id}` | Полная замена; требует актуальный `If-Match` |
| `PATCH /api/products/{id}` | Частичное изменение; требует актуальный `If-Match` |
| `DELETE /api/products/{id}` | Удаление товара; требует актуальный `If-Match` |
| `POST /api/orders` | Создание заказа из JSON |
| `GET /api/orders/{id}` | Получение заказа |
| `POST /api/orders/{id}/cancel` | Отмена заказа и возврат товара на склад |

Ошибки API возвращаются в формате `application/problem+json` с `traceId`. Валидация DTO выполняется через Data Annotations и `[ApiController]`; глобальный обработчик преобразует исключения в HTTP-ошибки.

## Скриншоты

- `скрины/01-каталог.png` — каталог товаров.
- `скрины/02-форма-заказа.png` — оформление заказа.
- `скрины/03-заказ-оформлен.png` — подтверждение с составом заказа.

## Пример запросов

Список товаров:

```powershell
Invoke-RestMethod http://localhost:5003/api/products
```

Создание товара (повтор запроса с тем же ключом вернёт исходный ответ):

```powershell
Invoke-RestMethod -Method Post http://localhost:5003/api/products `
  -Headers @{ "Idempotency-Key" = "demo-product-001" } `
  -ContentType "application/json; charset=utf-8" `
  -Body '{"name":"Keyboard","description":"Compact keyboard","price":4500,"stock":10}'
```

После получения `id` товара можно создать заказ:

```powershell
Invoke-RestMethod -Method Post http://localhost:5003/api/orders `
  -ContentType "application/json; charset=utf-8" `
  -Body '{"customerEmail":"buyer@example.com","items":[{"productId":"ВСТАВЬТЕ-GUID-ТОВАРА","quantity":1}]}'
```
