# HW5 — запросы к БД и ETag

Отдельная версия магазина из HW4 на ASP.NET Core MVC и REST API (.NET 8, SQLite). HW4 не изменяется. В HW5 API каталога поддерживает поиск, безопасную динамическую сортировку и пагинацию, а товары защищены от перезаписи устаревшей версии с помощью ETag и concurrency token EF Core.

## Запуск

Требуется .NET 8 SDK. Из папки `hw5` выполните:

```powershell
dotnet run --urls http://localhost:5005
```

При первом запуске база `shop.db` создаётся рядом с проектом и заполняется примерами товаров. Страница магазина: <http://localhost:5005>.

## MVC

- `/` — каталог товаров.
- `/Orders/Create` — форма заказа с серверной и клиентской валидацией.
- `/Orders/Details/{id}` — подтверждение и состав оформленного заказа.

## Запросы к каталогу

`GET /api/products` поддерживает параметры:

| Параметр | Назначение |
| --- | --- |
| `q` | Поиск по названию и описанию |
| `sort` | Список правил сортировки, например `name:asc,price:desc` |
| `page` | Номер страницы, начиная с 1 |
| `limit` | Размер страницы от 1 до 100 |

Разрешённые поля сортировки: `id`, `name`, `description`, `price`, `stock`, `version`. Направление задаётся явно как `asc` или `desc`. Неизвестные поля и неверный формат возвращают `400 Bad Request`. По умолчанию товары сортируются по названию; сортировка по ID добавляется как стабильный критерий для разбиения на страницы.

Ответ содержит `data` и метаданные страницы:

```json
{
  "data": [],
  "meta": {
    "page": 1,
    "limit": 20,
    "total": 4,
    "totalPages": 1,
    "hasNext": false,
    "hasPrev": false
  }
}
```

Пример:

```powershell
Invoke-RestMethod 'http://localhost:5005/api/products?q=лампа&sort=price:desc&page=1&limit=10'
```

## ETag и конкурентное обновление

Для товара ETag имеет формат `"product-<id>-v<version>"`. Поле `Version` в SQLite настроено как concurrency token и увеличивается при изменении товара и складского остатка, в том числе при создании/отмене заказа.

- `GET /api/products/{id}` возвращает `ETag`; совпавший `If-None-Match` возвращает `304 Not Modified`.
- `PUT`, `PATCH` и `DELETE /api/products/{id}` требуют актуальный `If-Match`.
- Без `If-Match` сервер возвращает `428 Precondition Required`.
- При устаревшем ETag сервер возвращает `412 Precondition Failed`.
- Если версия меняется между чтением и сохранением, EF Core обнаруживает конфликт concurrency; API также возвращает `412`.

Получить товар и его текущий ETag:

```powershell
$product = Invoke-WebRequest 'http://localhost:5005/api/products/ВСТАВЬТЕ-GUID'
$etag = $product.Headers.ETag
```

Условный GET:

```powershell
Invoke-WebRequest 'http://localhost:5005/api/products/ВСТАВЬТЕ-GUID' `
  -Headers @{ 'If-None-Match' = $etag }
```

Обновление с актуальной версией:

```powershell
Invoke-RestMethod -Method Put 'http://localhost:5005/api/products/ВСТАВЬТЕ-GUID' `
  -Headers @{ 'If-Match' = $etag } `
  -ContentType 'application/json; charset=utf-8' `
  -Body '{"name":"Новая лампа","description":"Настольная лампа","price":3500,"stock":9}'
```

После успешного изменения ответ содержит новый ETag. Повторный запрос с прежним ETag получает `412`.

## Остальные маршруты API

| Метод и путь | Назначение |
| --- | --- |
| `GET /api/products/{id}` | Товар, ETag и условный GET |
| `GET /api/products/by-ids?ids={guid},{guid}` | Поиск по ID через CSV model binder |
| `POST /api/products` | Создание товара; требует `Idempotency-Key` |
| `PUT /api/products/{id}` | Полная замена с `If-Match` |
| `PATCH /api/products/{id}` | Частичное изменение с `If-Match` |
| `DELETE /api/products/{id}` | Удаление с `If-Match` |
| `POST /api/orders` | Создание заказа из JSON |
| `GET /api/orders/{id}` | Получение заказа |
| `POST /api/orders/{id}/cancel` | Отмена заказа и возврат товара на склад |

Ошибки API возвращаются в формате `application/problem+json` с `traceId`.

## Скриншоты

- `скрины/01-каталог.png` — каталог.
- `скрины/02-форма-заказа.png` — форма заказа.
- `скрины/03-заказ-оформлен.png` — подтверждение заказа.
