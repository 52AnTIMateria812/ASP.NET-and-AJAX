# Fetch API, AbortController и защита от гонок

Этот конспект описывает клиентские HTTP-запросы в браузере: обработку HTTP-статусов, отмену, тайм-ауты и защиту интерфейса от устаревших ответов.

## 1. `fetch` и HTTP-статусы

`fetch()` возвращает Promise с объектом `Response`. Promise обычно успешно завершается даже при HTTP 404 или 500 — проверяйте `response.ok` или `response.status`.

```javascript
async function loadUsers(signal) {
  const response = await fetch('/api/users', { signal });

  if (!response.ok) {
    throw new Error(`HTTP ${response.status}: ${response.statusText}`);
  }

  return response.json();
}
```

Тело ответа читается один раз: например, через `json()`, `text()` или `blob()`. Перед выбором способа чтения можно проверить `Content-Type`.

## 2. Состояния запроса

Одно поле состояния помогает избежать противоречивых флагов вроде одновременно активной загрузки и уже полученной ошибки.

| Статус | Значение |
| --- | --- |
| `idle` | запрос ещё не запускался |
| `loading` | запрос выполняется |
| `success` | данные получены |
| `error` | произошла ошибка, требующая обработки |
| `aborted` | запрос отменён; это обычно не ошибка для пользователя |

## 3. Отмена через `AbortController`

Создайте новый контроллер для каждой отменяемой операции и передайте его `signal` в `fetch`. После `abort()` этот сигнал остаётся отменённым, поэтому следующий запрос требует новый контроллер.

```javascript
const controller = new AbortController();

try {
  const response = await fetch('/api/users', {
    signal: controller.signal,
  });

  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }

  const users = await response.json();
  renderUsers(users);
} catch (error) {
  if (error instanceof DOMException && error.name === 'AbortError') {
    return;
  }

  throw error;
}

// Вызывается, например, при закрытии диалога или смене страницы:
controller.abort();
```

Отмена нужна не только для скорости: она прекращает ненужную работу при уходе со страницы или замене поискового запроса. Не показывайте штатную отмену как обычную ошибку.

### Тайм-аут и несколько сигналов

В браузерах с поддержкой `AbortSignal.timeout()` время ожидания можно ограничить так:

```javascript
const response = await fetch('/api/report', {
  signal: AbortSignal.timeout(5000),
});
```

Для одновременной отмены пользователем и тайм-аута можно объединить сигналы:

```javascript
const signal = AbortSignal.any([
  userController.signal,
  AbortSignal.timeout(8000),
]);

const response = await fetch('/api/report', { signal });
```

Поддержку `AbortSignal.timeout()` и `AbortSignal.any()` проверьте для целевых браузеров. Совместимый вариант тайм-аута — `AbortController` вместе с `setTimeout`.

## 4. Гонки при быстром вводе

При поиске пользователь может отправить запросы `a`, `ab`, `abc`. Более ранний запрос иногда завершается последним и перезаписывает новые данные. Это называют гонкой запросов.

Отмена уменьшает ненужную работу, а номер запроса гарантирует, что состояние обновит только самый свежий результат:

```javascript
let activeController = null;
let latestRequestId = 0;

async function searchUsers(query, handlers) {
  activeController?.abort();

  const controller = new AbortController();
  activeController = controller;
  const requestId = ++latestRequestId;
  handlers.onLoading(true);

  const url = new URL('/api/users', window.location.origin);
  url.searchParams.set('q', query);

  try {
    const response = await fetch(url, { signal: controller.signal });
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    const users = await response.json();
    if (requestId !== latestRequestId) return;

    handlers.onSuccess(users);
  } catch (error) {
    if (requestId !== latestRequestId) return;
    if (error instanceof DOMException && error.name === 'AbortError') return;

    handlers.onError(error);
  } finally {
    if (requestId === latestRequestId) {
      handlers.onLoading(false);
    }
  }
}
```

Счётчик проверяется и в `catch`: старый запрос может завершиться ошибкой после того, как уже начался новый. `loading` также сбрасывает только актуальная операция.

## 5. Debounce

Debounce ждёт паузу в наборе текста и уменьшает число отправляемых запросов. Он не отменяет запрос, который уже ушёл в сеть, поэтому для поиска обычно используют и debounce, и `AbortController`.

```javascript
function debounce(callback, delay) {
  let timerId;

  return (...args) => {
    clearTimeout(timerId);
    timerId = setTimeout(() => callback(...args), delay);
  };
}

const searchAfterPause = debounce(searchUsers, 300);
```

## 6. React: отмена при очистке эффекта

При изменении URL старый эффект очищается. Cleanup отменяет предыдущий запрос, чтобы он не обновлял состояние компонента после смены данных или размонтирования.

```javascript
function useUsers(url) {
  const [state, setState] = useState({
    status: 'idle',
    data: null,
    error: null,
  });

  useEffect(() => {
    if (!url) return;

    const controller = new AbortController();
    setState({ status: 'loading', data: null, error: null });

    async function load() {
      try {
        const response = await fetch(url, { signal: controller.signal });
        if (!response.ok) {
          throw new Error(`HTTP ${response.status}`);
        }

        const data = await response.json();
        if (!controller.signal.aborted) {
          setState({ status: 'success', data, error: null });
        }
      } catch (error) {
        if (error instanceof DOMException && error.name === 'AbortError') return;
        if (!controller.signal.aborted) {
          setState({ status: 'error', data: null, error });
        }
      }
    }

    void load();
    return () => controller.abort();
  }, [url]);

  return state;
}
```

Если эффект зависит от объекта параметров, создавайте его внутри эффекта или стабилизируйте зависимости, чтобы не запускать запрос при каждом рендере.

## 7. Защита повторной отправки формы

Пока форма отправляется, кнопку можно отключить и игнорировать повторное нажатие:

```javascript
if (isSubmitting) return;

setIsSubmitting(true);
try {
  await submitForm();
} finally {
  setIsSubmitting(false);
}
```

Это улучшает UX, но не гарантирует, что сервер выполнит операцию один раз: запрос может повториться из другой вкладки или после сетевого сбоя. Для важных операций серверу нужна идемпотентность, например обработка `Idempotency-Key`.

## 8. Единая обёртка над `fetch`

Общая функция `safeFetch` может унифицировать:

1. проверку `response.ok`;
2. сериализацию JSON-тела и добавление `Accept`;
3. обработку сигнала отмены и тайм-аута;
4. разбор успешного ответа, пустого `204` и структурированной ошибки;
5. возврат единого результата или нормализованного исключения.

До реализации выберите один контракт: отмена либо возвращается отдельным состоянием, либо выбрасывается как специальная ошибка. Не смешивайте способы обработки в разных методах.

Сетевая ошибка часто проявляется как `TypeError`, но этот тип также возникает при некорректном вызове API. Не считайте любой `TypeError` доказательством отсутствия сети.

## Краткая памятка

- Проверяйте `response.ok`: HTTP 4xx/5xx не отклоняют Promise `fetch`.
- Передавайте `signal` во все запросы, которые должны отменяться.
- Не сообщайте `AbortError` пользователю как обычную ошибку.
- Для поиска применяйте debounce, отмену предыдущего запроса и проверку актуального ID.
- Сбрасывайте состояние загрузки только для последнего запроса.
- В React отменяйте работу в cleanup `useEffect`.
- Клиентская блокировка повторной отправки не заменяет серверную идемпотентность.
