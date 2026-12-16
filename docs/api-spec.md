# Спецификация REST API — АС «Сказочный берег» (АС-БРОНЬ)

## 1. Общие сведения об API

| Параметр | Значение |
| :--- | :--- |
| **Наименование системы** | Автоматизированная система бронирования домов для базы отдыха «Сказочный берег» (АС-БРОНЬ) |
| **Базовый URL / Формат** | `/api`; `application/json` (ошибки — `application/problem+json`) |
| **Схема авторизации** | JWT Bearer (заголовок `Authorization: Bearer <token>`) |
| **Роли пользователей** | `Client` (гость/пользователь), `Manager` (сотрудник базы отдыха), `Admin` (администратор) |
| **Обоснование исключений** | Для `audit_logs` разрешён только `GET` (журнал аудита неизменяем для обеспечения целостности истории). Для `bookings` запрещён `DELETE` (отменённые или завершённые брони сохраняются в БД для финансовой и статистической отчётности; отмена выполняется через бизнес-эндпоинт). Таблица `additional_options_has_bookings` управляется через составной объект бронирования. |

### Таблица А.1 — Реестр эндпоинтов API

| № | Группа | Метод | URL | Назначение | Роль | Коды |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | Auth | POST | `/api/auth/login` | Вход по логину/паролю и выдача JWT | Все | 200, 400, 401 |
| 2 | CRUD | GET | `/api/houses` | Список домов с фильтрацией по датам и параметрам | Все | 200, 400 |
| 3 | CRUD | GET | `/api/houses/{id}` | Карточка дома по ID | Все | 200, 404 |
| 4 | CRUD | POST | `/api/houses` | Добавление нового дома | Admin | 201, 400, 401, 403, 409 |
| 5 | CRUD | PUT | `/api/houses/{id}` | Редактирование данных дома | Admin, Manager | 200, 400, 401, 403, 404 |
| 6 | CRUD | DELETE | `/api/houses/{id}` | Удаление дома из фонда | Admin | 204, 401, 403, 404, 409 |
| 7 | CRUD | GET | `/api/categories` | Список категорий комфорта | Все | 200 |
| 8 | CRUD | POST / PUT / DELETE | `/api/categories` (`/{id}`) | Управление категориями комфорта | Admin | 200, 201, 204, 400, 401, 403, 404, 409 |
| 9 | CRUD | GET | `/api/areas` | Список зон расположения на базе | Все | 200 |
| 10 | CRUD | POST / PUT / DELETE | `/api/areas` (`/{id}`) | Управление зонами расположения | Admin | 200, 201, 204, 400, 401, 403, 404, 409 |
| 11 | CRUD | GET | `/api/additional-options` | Список доп. опций (мангал, беседка и др.) | Все | 200 |
| 12 | CRUD | POST / PUT / DELETE | `/api/additional-options` (`/{id}`) | Управление дополнительными опциями | Admin | 200, 201, 204, 400, 401, 403, 404, 409 |
| 13 | CRUD | GET / POST / PUT / DELETE | `/api/users` (`/{id}`) | Регистрация клиента и управление пользователями | Все (POST), Client (свой), Admin | 200, 201, 204, 400, 401, 403, 404, 409 |
| 14 | CRUD | GET | `/api/bookings` и `/{id}` | Просмотр списка броней и деталей брони | Client (свои), Manager, Admin | 200, 401, 403, 404 |
| 15 | Бизнес | POST | `/api/bookings` | Отправка запроса на бронь дома (проверка дат) | Client, Manager, Admin | 201, 400, 401, 404, 409 |
| 16 | Бизнес | POST | `/api/bookings/{id}/confirm` | Подтверждение брони сотрудником | Manager, Admin | 200, 401, 403, 404, 409 |
| 17 | Бизнес | POST | `/api/bookings/{id}/deposit-refund` | Осмотр дома при выезде и возврат залога | Manager, Admin | 200, 400, 401, 403, 404 |
| 18 | Журнал | GET | `/api/audit-logs` | Просмотр журнала аудита БД | Admin | 200, 401, 403 |
| 19 | Отчёты | GET | `/api/reports/{reportName}` | 3 отчёта: `bookings-summary`, `popular-houses`, `additional-options-stats` | Manager, Admin | 200, 400, 401, 403 |

---

## 2. Описание контрактов эндпоинтов

### POST /api/auth/login — Авторизация и выдача JWT (Роль: Все)
* **Поля запроса:**
  * `login` (string, обязательно, 3–45 симв.) — логин пользователя;
  * `password` (string, обязательно, 6–100 симв.) — пароль.
* **Пример Request JSON:**
  ```json
  {
    "login": "ivanov_client",
    "password": "MyStrongPassword123"
  }
  ```
* **Пример Response 200:**
  ```json
  {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "userId": 12,
    "fullName": "Петров Алексей Сергеевич",
    "role": "Client"
  }
  ```
* **Возможные ошибки:** 400 (некорректный формат запроса), 401 (неверный логин или пароль).

---

### GET /api/houses — Список домов с поиском свободных на даты (Роль: Все)
* **Параметры:**
  * `query`: `dateIn` (date?, формат YYYY-MM-DD), `dateOut` (date?, формат YYYY-MM-DD), `categoryId` (int?), `areaId` (int?), `minCapacity` (int?), `maxPrice` (decimal?), `sortBy` (string?: `price_asc`, `price_desc`, `capacity`), `page` (int, по умолчанию 1), `pageSize` (int, по умолчанию 20).
* **Пример Response 200:**
  ```json
  {
    "totalCount": 1,
    "page": 1,
    "pageSize": 20,
    "items": [
      {
        "idHouse": 5,
        "code": "Д-12",
        "capacity": 4,
        "housePrice": 5000.00,
        "categoryId": 2,
        "categoryName": "Стандарт",
        "areaId": 1,
        "areaName": "У водоёма",
        "totalDailyPrice": 6500.00
      }
    ]
  }
  ```
* **Возможные ошибки:** 400 (`dateIn >= dateOut` или неверные параметры пагинации).

---

### GET /api/houses/{id} — Карточка дома по ID (Роль: Все)
* **Параметры:** `path`: `{id: int}`
* **Пример Response 200:**
  ```json
  {
    "idHouse": 5,
    "code": "Д-12",
    "capacity": 4,
    "housePrice": 5000.00,
    "category": {
      "idCategory": 2,
      "categoryName": "Стандарт",
      "categoryPrice": 1000.00,
      "description": "Дом с санузлом и кухней"
    },
    "area": {
      "idAreas": 1,
      "name": "У водоёма",
      "areaPrice": 500.00
    }
  }
  ```
* **Возможные ошибки:** 404 (дом с указанным ID не найден).

---

### POST /api/houses — Добавление нового дома (Роль: Admin)
* **Поля запроса:**
  * `code` (string, обязательно, 1–45 симв.) — уникальный номер/код дома;
  * `capacity` (int, обязательно, 1..20) — вместимость (спальных мест);
  * `housePrice` (decimal, обязательно, >= 0) — базовая стоимость дома;
  * `hCategoryId` (int, обязательно, > 0) — ID категории комфорта;
  * `hIdAreas` (int, обязательно, > 0) — ID зоны расположения.
* **Пример Request JSON:**
  ```json
  {
    "code": "Л-04",
    "capacity": 6,
    "housePrice": 8500.00,
    "hCategoryId": 3,
    "hIdAreas": 2
  }
  ```
* **Пример Response 201:**
  ```json
  {
    "idHouse": 15,
    "code": "Л-04",
    "capacity": 6,
    "housePrice": 8500.00,
    "hCategoryId": 3,
    "hIdAreas": 2
  }
  ```
* **Возможные ошибки:** 400 (ошибка валидации), 401 (нет токена), 403 (нет прав доступа), 409 (дом с таким `code` уже существует).

---

### PUT /api/houses/{id} — Редактирование данных дома (Роль: Admin, Manager)
* **Параметры:** `path`: `{id: int}`
* **Поля запроса:** `code` (string, обяз.), `capacity` (int, обяз.), `housePrice` (decimal, обяз.), `hCategoryId` (int, обяз.), `hIdAreas` (int, обяз.).
* **Пример Request JSON:**
  ```json
  {
    "code": "Л-04",
    "capacity": 8,
    "housePrice": 9000.00,
    "hCategoryId": 3,
    "hIdAreas": 2
  }
  ```
* **Пример Response 200:**
  ```json
  {
    "idHouse": 15,
    "code": "Л-04",
    "capacity": 8,
    "housePrice": 9000.00,
    "hCategoryId": 3,
    "hIdAreas": 2
  }
  ```
* **Возможные ошибки:** 400 (валидация), 401 (нет токена), 403 (чужая роль), 404 (дом не найден).

---

### DELETE /api/houses/{id} — Удаление дома (Роль: Admin)
* **Параметры:** `path`: `{id: int}`
* **Пример Response 204:** (пустое тело ответа)
* **Возможные ошибки:** 401 (нет токена), 403 (чужая роль), 404 (дом не найден), 409 (нельзя удалить дом, на который есть бронирования).

---

### GET /api/categories, POST /api/categories, PUT /api/categories/{id}, DELETE /api/categories/{id} — Справочник категорий
* **Роли:** `GET` — Все; `POST`, `PUT`, `DELETE` — `Admin`.
* **Параметры:** `path`: `{id: int}` (для `PUT`/`DELETE`).
* **Поля запроса (POST/PUT):**
  * `categoryName` (string, обязательно, 2–45 симв., уникально);
  * `categoryPrice` (decimal, обязательно, >= 0);
  * `description` (string?, до 255 симв.).
* **Пример Request JSON:**
  ```json
  {
    "categoryName": "Люкс",
    "categoryPrice": 3000.00,
    "description": "Двухэтажный коттедж с сауной и террасой"
  }
  ```
* **Пример Response 201 / 200:**
  ```json
  {
    "idCategory": 3,
    "categoryName": "Люкс",
    "categoryPrice": 3000.00,
    "description": "Двухэтажный коттедж с сауной и террасой"
  }
  ```
* **Возможные ошибки:** 400 (валидация), 401 (нет токена), 403 (чужая роль), 404 (не найдено), 409 (дубликат названия или категория привязана к домам).

---

### GET /api/areas, POST /api/areas, PUT /api/areas/{id}, DELETE /api/areas/{id} — Справочник зон территории
* **Роли:** `GET` — Все; `POST`, `PUT`, `DELETE` — `Admin`.
* **Параметры:** `path`: `{id: int}` (для `PUT`/`DELETE`).
* **Поля запроса (POST/PUT):**
  * `name` (string, обязательно, 2–45 симв., уникально);
  * `areaPrice` (decimal, обязательно, >= 0).
* **Пример Request JSON:**
  ```json
  {
    "name": "Лесная зона",
    "areaPrice": 800.00
  }
  ```
* **Пример Response 201 / 200:**
  ```json
  {
    "idAreas": 2,
    "name": "Лесная зона",
    "areaPrice": 800.00
  }
  ```
* **Возможные ошибки:** 400 (валидация), 401 (нет токена), 403 (чужая роль), 404 (не найдено), 409 (дубликат или зона привязана к домам).

---

### GET /api/additional-options, POST /api/additional-options, PUT /api/additional-options/{id}, DELETE /api/additional-options/{id} — Дополнительные опции
* **Роли:** `GET` — Все; `POST`, `PUT`, `DELETE` — `Admin`.
* **Параметры:** `path`: `{id: int}` (для `PUT`/`DELETE`).
* **Поля запроса (POST/PUT):**
  * `optionName` (string, обязательно, 2–45 симв., уникально);
  * `optionPrice` (decimal, обязательно, >= 0).
* **Пример Request JSON:**
  ```json
  {
    "optionName": "Мангал",
    "optionPrice": 500.00
  }
  ```
* **Пример Response 201 / 200:**
  ```json
  {
    "idAdditionalOptions": 1,
    "optionName": "Мангал",
    "optionPrice": 500.00
  }
  ```
* **Возможные ошибки:** 400 (валидация), 401 (нет токена), 403 (чужая роль), 404 (не найдено), 409 (дубликат или опция используется в бронях).

---

### GET /api/users, GET /api/users/{id}, POST /api/users, PUT /api/users/{id}, DELETE /api/users/{id} — Пользователи
* **Роли:** `POST` — Все (регистрация `Client`) и `Admin`; `GET` (список) / `DELETE` — `Admin`; `GET /{id}` / `PUT /{id}` — `Admin`, `Client` (только свой профиль).
* **Параметры:** `path`: `{id: int}` | `query` (для списка): `role` (string?), `search` (string?), `page` (int, 1), `pageSize` (int, 20).
* **Поля запроса (POST/PUT):**
  * `fullName` (string, обязательно, 2–100 симв.);
  * `birthday` (date, обязательно, формат `YYYY-MM-DD`, возраст >= 18 лет);
  * `login` (string, обязательно, 3–45 симв., уникальный);
  * `password` (string, обязательно при создании, 6–100 симв.);
  * `role` (string, опционально, по умолчанию `Client`).
* **Пример Request JSON:**
  ```json
  {
    "fullName": "Смирнова Елена Викторовна",
    "birthday": "1995-04-18",
    "login": "smirnova_e",
    "password": "UserPass2026"
  }
  ```
* **Пример Response 201 (без поля password):**
  ```json
  {
    "idUsers": 24,
    "fullName": "Смирнова Елена Викторовна",
    "birthday": "1995-04-18",
    "role": "Client",
    "login": "smirnova_e"
  }
  ```
* **Возможные ошибки:** 400 (валидация), 401 (нет токена), 403 (чужая роль), 404 (не найдено), 409 (логин занят или есть связанные брони).

---

### GET /api/bookings и GET /api/bookings/{id} — Просмотр бронирований (Роли: Client, Manager, Admin)
* **Параметры:** `path`: `{id: int}` | `query`: `dateFrom` (date?), `dateTo` (date?), `houseId` (int?), `depositRefund` (tinyint?: `0` или `1`), `page` (int, 1), `pageSize` (int, 20).
* **Пример Response 200 (GET /api/bookings/{id}):**
  ```json
  {
    "idBookings": 105,
    "dateIn": "2026-08-01",
    "dateOut": "2026-08-05",
    "deposit": 3000.00,
    "depositRefund": 0,
    "createdAt": "2026-07-20T14:30:00",
    "house": { "idHouse": 5, "code": "Д-12" },
    "client": { "idUsers": 12, "fullName": "Петров Алексей Сергеевич" },
    "employee": { "idUsers": 2, "fullName": "Иванова Мария Петровна" },
    "additionalOptions": [
      { "idAdditionalOptions": 1, "optionName": "Мангал", "optionPrice": 500.00 }
    ]
  }
  ```
* **Возможные ошибки:** 401 (нет токена), 403 (чужая бронь), 404 (бронь не найдена).

---

### POST /api/bookings — Создание заявки на бронь дома (Бизнес-операция из BPMN) (Роли: Client, Manager, Admin)
* **Поля запроса:**
  * `bIdHouse` (int, обязательно, > 0) — ID выбранного дома;
  * `dateIn` (date, обязательно, >= текущей даты) — дата заезда;
  * `dateOut` (date, обязательно, > `dateIn`) — дата выезда;
  * `deposit` (decimal, обязательно, >= 0) — сумма залога;
  * `idUsersClient` (int?, опционально — для `Client` берётся из JWT, для сотрудников передаётся явно);
  * `additionalOptionIds` (int[]?, опционально) — массив ID выбранных доп. опций.
* **Пример Request JSON:**
  ```json
  {
    "bIdHouse": 5,
    "dateIn": "2026-08-01",
    "dateOut": "2026-08-05",
    "deposit": 3000.00,
    "additionalOptionIds": [1, 2]
  }
  ```
* **Пример Response 201:**
  ```json
  {
    "idBookings": 105,
    "bIdHouse": 5,
    "dateIn": "2026-08-01",
    "dateOut": "2026-08-05",
    "deposit": 3000.00,
    "depositRefund": 0,
    "createdAt": "2026-07-20T14:30:00",
    "idUsersClient": 12,
    "idUsersEmployee": null,
    "additionalOptionIds": [1, 2]
  }
  ```
* **Возможные ошибки:** 400 (неверные даты), 401 (нет токена), 404 (дом или опция не найдены), 409 (дом уже занят на выбранные даты).

---

### POST /api/bookings/{id}/confirm — Подтверждение брони сотрудником (Бизнес-операция из BPMN) (Роли: Manager, Admin)
* **Параметры:** `path`: `{id: int}`
* **Пример Request JSON:** `{}` (пустое тело, ID сотрудника `idUsersEmployee` берётся из JWT-токена).
* **Пример Response 200:**
  ```json
  {
    "idBookings": 105,
    "status": "Confirmed",
    "idUsersEmployee": 2,
    "employeeName": "Иванова Мария Петровна"
  }
  ```
* **Возможные ошибки:** 401 (нет токена), 403 (роль `Client`), 404 (бронь не найдена), 409 (бронь уже подтверждена).

---

### POST /api/bookings/{id}/deposit-refund — Осмотр дома и возврат/удержание залога (Бизнес-операция из BPMN) (Роли: Manager, Admin)
* **Параметры:** `path`: `{id: int}`
* **Поля запроса:**
  * `depositRefund` (int, обязательно, `0` или `1`) — `1` (дом в порядке, залог возвращён) или `0` (залог удержан базой отдыха);
  * `comment` (string?, до 255 симв.) — комментарий по результатам осмотра.
* **Пример Request JSON:**
  ```json
  {
    "depositRefund": 1,
    "comment": "Дом сдан в надлежащем состоянии, залог возвращён"
  }
  ```
* **Пример Response 200:**
  ```json
  {
    "idBookings": 105,
    "deposit": 3000.00,
    "depositRefund": 1
  }
  ```
* **Возможные ошибки:** 400 (неверное значение `depositRefund`), 401 (нет токена), 403 (роль `Client`), 404 (бронь не найдена).

---

### GET /api/audit-logs — Просмотр журнала аудита (Роль: Admin)
* **Параметры:** `query`: `tableName` (string?), `actionType` (string?), `from` (datetime?), `to` (datetime?), `page` (int, 1), `pageSize` (int, 50).
* **Пример Response 200:**
  ```json
  {
    "totalCount": 1,
    "page": 1,
    "pageSize": 50,
    "items": [
      {
        "idLogs": 410,
        "tableName": "bookings",
        "recordId": 105,
        "actionType": "INSERT",
        "actionTime": "2026-07-20T14:30:00"
      }
    ]
  }
  ```
* **Возможные ошибки:** 401 (нет токена), 403 (чужая роль).

---

### GET /api/reports/bookings-summary — Отчёт 1: Сводка броней по категориям за период (Роли: Manager, Admin)
* **Параметры:** `query`: `from` (date, обязательно), `to` (date, обязательно).
* **Пример Response 200:**
  ```json
  [
    {
      "categoryId": 2,
      "categoryName": "Стандарт",
      "bookingsCount": 34,
      "totalDeposits": 102000.00,
      "avgStayDays": 3.8
    }
  ]
  ```
* **Возможные ошибки:** 400 (`from > to` или неверная дата), 401 (нет токена), 403 (роль `Client`).

---

### GET /api/reports/popular-houses — Отчёт 2: Рейтинг популярности домов (Роли: Manager, Admin)
* **Параметры:** `query`: `from` (date, обязательно), `to` (date, обязательно), `limit` (int, опционально, по умолчанию 10, 1..50).
* **Пример Response 200:**
  ```json
  [
    {
      "idHouse": 5,
      "code": "Д-12",
      "categoryName": "Стандарт",
      "bookingsCount": 18,
      "maxStayDays": 10,
      "avgStayDays": 4.2
    }
  ]
  ```
* **Возможные ошибки:** 400 (`from > to` или некорректный `limit`), 401 (нет токена), 403 (роль `Client`).

---

### GET /api/reports/additional-options-stats — Отчёт 3: Статистика по дополнительным опциям (Роли: Manager, Admin)
* **Параметры:** `query`: `from` (date, обязательно), `to` (date, обязательно).
* **Пример Response 200:**
  ```json
  [
    {
      "idAdditionalOptions": 1,
      "optionName": "Мангал",
      "timesOrdered": 42,
      "totalRevenue": 21000.00
    }
  ]
  ```
* **Возможные ошибки:** 400 (`from > to`), 401 (нет токена), 403 (роль `Client`).
