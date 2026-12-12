# HW9 — Cookie и JWT Bearer authentication

Учебное ASP.NET Core приложение показывает аутентификацию для браузерных страниц и API:

- Cookie-вход и выход с отзывом серверной сессии;
- JWT Bearer access token с проверкой issuer, audience, подписи и срока действия;
- refresh token с одноразовой ротацией;
- роли `user` и `admin` и отдельные политики для страниц и API;
- antiforgery-защиту форм;
- выбор схемы по заголовку `Authorization`.

## Запуск

Нужен .NET 8 SDK. Из корня репозитория запустите:

```powershell
dotnet run --project .\hw9\HW9.csproj
```

Откройте HTTP или HTTPS адрес, выведенный командой. На главной странице есть переход ко входу и инструкции для API.

Демо-пользователи:

| Логин | Пароль | Роли |
| --- | --- | --- |
| `alice` | `p@ss` | `user`, `admin` |
| `bob` | `p@ss` | `user` |

Пароли для демо хранятся в памяти в виде хэшей, создаваемых `PasswordHasher`. Пользователи и сессии сбрасываются при перезапуске.

Ключи ASP.NET Core Data Protection сохраняются локально в `App_Data/keys`; каталог исключён из Git. В production ключи нужно хранить в защищённом постоянном хранилище, доступном всем экземплярам приложения.

## Проверка API

Получите пару токенов:

```powershell
$tokens = Invoke-RestMethod -Method Post `
  -Uri http://localhost:5279/api/token `
  -ContentType 'application/json' `
  -Body '{"username":"alice","password":"p@ss"}'
```

Вызовите защищённые маршруты:

```powershell
$headers = @{ Authorization = "Bearer $($tokens.accessToken)" }
Invoke-RestMethod -Uri http://localhost:5279/api/me -Headers $headers
Invoke-RestMethod -Uri http://localhost:5279/api/admin -Headers $headers
```

Обновите токены. Старый refresh token после этого повторно использовать нельзя:

```powershell
$updated = Invoke-RestMethod -Method Post `
  -Uri http://localhost:5279/api/token/refresh `
  -ContentType 'application/json' `
  -Body (@{ refreshToken = $tokens.refreshToken } | ConvertTo-Json)
```

Пользователь `bob` получает `401` на `/api/admin`, поскольку у него нет роли `admin`.

## Настройка ключа

Ключ в `appsettings.json` — только демонстрационное значение. Перед публикацией или развёртыванием задайте свой секрет через переменную окружения `Jwt__Key` либо Secret Manager. Не используйте учебный ключ в реальном приложении.

Хранилища пользователей, Cookie-сессий и refresh-токенов здесь in-memory: это упрощение для учебной демонстрации, не для production. В реальном приложении нужны постоянная БД, ограничение частоты входа, безопасное хранилище секретов и HTTPS.
