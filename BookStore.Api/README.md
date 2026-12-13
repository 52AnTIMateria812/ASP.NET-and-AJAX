# BookStore.Api

Учебный Web API на .NET 8 с версиями API, Swagger, feature flags и in-memory хранилищем книг.

## Запуск

```powershell
dotnet run --project .\BookStore.Api\BookStore.Api.csproj
```

Swagger UI доступен в Development по адресу `/swagger`.

## Маршруты

| Маршрут | Описание |
| --- | --- |
| `GET /api/books` | Версия v1 по умолчанию |
| `/api/v1/books` | Устаревшая версия v1 |
| `/api/v2/books` | Версия v2, цена возвращается объектом `Money` |
| `GET /api/books?api-version=2.0` | Выбор v2 через query |
| `GET /api/books` с заголовком `api-version: 2.0` | Выбор v2 через header |

Ответы v1 включают заголовки `Deprecation`, `Sunset`, `Link` и `Warning`.
Версия v2 управляется флагом `FeatureManagement:BooksV2`. Поле `fullName` в
ответе v1 включается флагом `FeatureManagement:UseFullNameField`.

Обе версии поддерживают чтение списка/книги, создание и удаление книги
(удаление доступно в v1). Данные хранятся в памяти и сбрасываются при перезапуске.

## Примеры запросов

```http
GET /api/v1/books
GET /api/v2/books
GET /api/books?api-version=2.0
```

Создание в v1:

```json
{
  "title": "Refactoring",
  "author": "Martin Fowler",
  "price": 2500,
  "isbn": "978-0134757599"
}
```

Создание в v2:

```json
{
  "title": "Refactoring",
  "author": "Martin Fowler",
  "price": {
    "amount": 2500,
    "currency": "RUB"
  },
  "isbn": "978-0134757599"
}
```

## Manual smoke tests

1. Проверьте `GET /api/v1/books`: ответ содержит список книг и заголовки
   `Deprecation`, `Sunset`, `Link` и `Warning`.
2. Проверьте `GET /api/v2/books`: в каждой книге поле `price` содержит
   `amount` и `currency`, а заголовка `Deprecation` нет.
3. Проверьте варианты выбора v2 через `?api-version=2.0` и заголовок
   `api-version: 2.0`.
4. Создайте книгу через `POST /api/v2/books` с JSON из примера и проверьте
   статус `201` и сохранение валюты.
5. Отправьте цену `0` и проверьте, что API возвращает `400`.
6. Отключите `BooksV2` в `appsettings.json`, перезапустите приложение и
   проверьте, что v2 отвечает `404`. Отключение `UseFullNameField` убирает
   поле `fullName` из ответа v1.
7. Откройте `/swagger` и убедитесь, что доступны документы v1 и v2.
