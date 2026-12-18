# Спецификация REST API — АС «Сказочный берег» (АС-БРОНЬ)

## 1. Общие сведения об API

| Параметр | Значение |
| :--- | :--- |
| **Наименование системы** | Автоматизированная система бронирования домов для базы отдыха «Сказочный берег» (АС-БРОНЬ) |
| **Базовый URL / Формат** | `/api`; `application/json` (ошибки — `application/problem+json`) |
| **Схема авторизации** | JWT Bearer (заголовок `Authorization: Bearer <token>`) |
| **Роли пользователей** | `Client` (гость/пользователь), `Manager` (сотрудник базы отдыха), `Admin` (администратор) |
| **Обоснование исключений** | Для `audit_logs` разрешён только `GET` (журнал аудита неизменяем для обеспечения целостности истории). Для `bookings` запрещён `DELETE` (отменённые или завершённые брони сохраняются в БД для финансовой и статистической отчётности; отмена выполняется через бизнес-эндпоинт `POST /api/bookings/{id}/cancel`). Таблица `additional_options_has_bookings` управляется через составной объект бронирования. |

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
| 8 | CRUD | GET | `/api/categories/{id}` | Получение категории комфорта по ID | Все | 200, 404 |
| 9 | CRUD | POST | `/api/categories` | Добавление категории комфорта | Admin | 201, 400, 401, 403, 409 |
| 10 | CRUD | PUT | `/api/categories/{id}` | Обновление категории и цены | Admin | 200, 400, 401, 403, 404 |
| 11 | CRUD | DELETE | `/api/categories/{id}` | Удаление категории комфорта | Admin | 204, 401, 403, 404, 409 |
| 12 | CRUD | GET | `/api/areas` | Список зон расположения на базе | Все | 200 |
| 13 | CRUD | GET | `/api/areas/{id}` | Получение зоны расположения по ID | Все | 200, 404 |
| 14 | CRUD | POST | `/api/areas` | Добавление зоны расположения | Admin | 201, 400, 401, 403, 409 |
| 15 | CRUD | PUT | `/api/areas/{id}` | Обновление зоны и цены | Admin | 200, 400, 401, 403, 404 |
| 16 | CRUD | DELETE | `/api/areas/{id}` | Удаление зоны расположения | Admin | 204, 401, 403, 404, 409 |
| 17 | CRUD | GET | `/api/additional-options` | Список дополнительных опций (мангал, беседка и др.) | Все | 200 |
| 18 | CRUD | GET | `/api/additional-options/{id}` | Получение дополнительной опции по ID | Все | 200, 404 |
| 19 | CRUD | POST | `/api/additional-options` | Добавление новой опции | Admin | 201, 400, 401, 403, 409 |
| 20 | CRUD | PUT | `/api/additional-options/{id}` | Изменение опции и стоимости | Admin | 200, 400, 401, 403, 404 |
| 21 | CRUD | DELETE | `/api/additional-options/{id}` | Удаление опции | Admin | 204, 401, 403, 404, 409 |
| 22 | CRUD | GET | `/api/users` | Список пользователей (для выбора клиента сотрудником) | Manager, Admin | 200, 401, 403 |
| 23 | CRUD | GET | `/api/users/{id}` | Профиль пользователя по ID | Client (свой), Manager, Admin | 200, 401, 403, 404 |
| 24 | CRUD | POST | `/api/users` | Регистрация нового клиента | Все | 201, 400, 409 |
| 25 | CRUD | PUT | `/api/users/{id}` | Обновление личных данных профиля (без смены роли) | Client (свой), Admin | 200, 400, 401, 403, 404 |
| 26 | Бизнес | PATCH | `/api/users/{id}/role` | Изменение роли пользователя | Admin | 200, 400, 401, 403, 404 |
| 27 | Бизнес | POST | `/api/users/{id}/change-password` | Смена пароля учётной записи | Client (свой), Manager (свой), Admin | 200, 400, 401, 403, 404 |
| 28 | CRUD | DELETE | `/api/users/{id}` | Удаление учётной записи | Admin | 204, 401, 403, 404, 409 |
| 29 | CRUD | GET | `/api/bookings` | Список броней (клиент видит только свои) | Client, Manager, Admin | 200, 401 |
| 30 | CRUD | GET | `/api/bookings/{id}` | Детали брони, статус, комментарий осмотра и доп. опции | Client (своя), Manager, Admin | 200, 401, 403, 404 |
| 31 | Бизнес | POST | `/api/bookings` | Отправка запроса на бронь дома (расчёт залога сервером) | Client, Manager, Admin | 201, 400, 401, 404, 409 |
| 32 | Бизнес | POST | `/api/bookings/{id}/confirm` | Подтверждение брони сотрудником (по BPMN) | Manager, Admin | 200, 401, 403, 404, 409 |
| 33 | Бизнес | POST | `/api/bookings/{id}/cancel` | Отмена бронирования (по BPMN) | Client (своя), Manager, Admin | 200, 401, 403, 404, 409 |
| 34 | Бизнес | POST | `/api/bookings/{id}/deposit-refund` | Осмотр дома при выезде и возврат/удержание залога | Manager, Admin | 200, 400, 401, 403, 404 |
| 35 | Журнал | GET | `/api/audit-logs` | Просмотр журнала аудита действий в БД (только чтение) | Admin | 200, 401, 403 |
| 36 | Отчёт 1 | GET | `/api/reports/bookings-summary` | Статистика броней и сумма залогов по категориям за период | Manager, Admin | 200, 400, 401, 403 |
| 37 | Отчёт 2 | GET | `/api/reports/popular-houses` | Топ домов по количеству броней и средней длительности | Manager, Admin | 200, 400, 401, 403 |
| 38 | Отчёт 3 | GET | `/api/reports/additional-options-stats` | Востребованность доп. опций и выручка по ним за период | Manager, Admin | 200, 400, 401, 403 |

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
  * `query`: `dateIn` (date?, формат `YYYY-MM-DD`), `dateOut` (date?, формат `YYYY-MM-DD`), `categoryId` (int?), `areaId` (int?), `minCapacity` (int?), `maxPrice` (decimal?), `sortBy` (string?: `price_asc`, `price_desc`, `capacity`), `page` (int, по умолчанию 1), `pageSize` (int, по умолчанию 20).
* **Пример Response 200:**
  ```json
  {
    "totalCount": 1,
    "page": 1,
    "pageSize": 20,
    "items": [
      {
        "id": 5,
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
    "id": 5,
    "code": "Д-12",
    "capacity": 4,
    "housePrice": 5000.00,
    "category": {
      "id": 2,
      "categoryName": "Стандарт",
      "categoryPrice": 1000.00,
      "description": "Дом с санузлом и кухней"
    },
    "area": {
      "id": 1,
      "name": "У водоёма",
      "areaPrice": 500.00
    }
  }
  ```
* **Возможные ошибки:** 404 (дом с указанным ID не найден).

---

### POST /api/houses и PUT /api/houses/{id} — Создание и редактирование дома
* **Роли:** `POST` — `Admin`; `PUT` — `Admin`, `Manager`.
* **Параметры:** `path`: `{id: int}` (для `PUT`).
* **Поля запроса:**
  * `code` (string, обязательно, 1–45 симв.) — уникальный номер/код дома;
  * `capacity` (int, обязательно, 1..20) — вместимость (спальных мест);
  * `housePrice` (decimal, обязательно, >= 0) — базовая стоимость дома;
  * `categoryId` (int, обязательно, > 0) — ID категории комфорта;
  * `areaId` (int, обязательно, > 0) — ID зоны расположения.
* **Пример Request JSON:**
  ```json
  {
    "code": "Л-04",
    "capacity": 6,
    "housePrice": 8500.00,
    "categoryId": 3,
    "areaId": 2
  }
  ```
* **Пример Response 201 / 200:**
  ```json
  {
    "id": 15,
    "code": "Л-04",
    "capacity": 6,
    "housePrice": 8500.00,
    "categoryId": 3,
    "areaId": 2
  }
  ```
* **Возможные ошибки:** 400 (ошибка валидации), 401 (нет токена), 403 (нет прав доступа), 404 (дом/категория/зона не найдены), 409 (дом с таким `code` уже существует).

---

### DELETE /api/houses/{id} — Удаление дома (Роль: Admin)
* **Параметры:** `path`: `{id: int}`
* **Пример Response 204:** (пустое тело ответа)
* **Возможные ошибки:** 401 (нет токена), 403 (чужая роль), 404 (дом не найден), 409 (нельзя удалить дом, на который есть бронирования).

---

### GET /api/categories, GET /api/categories/{id}, POST /api/categories, PUT /api/categories/{id}, DELETE /api/categories/{id} — Справочник категорий
* **Роли:** `GET` (список и по ID) — Все; `POST`, `PUT`, `DELETE` — `Admin`.
* **Параметры:** `path`: `{id: int}` (для `GET /{id}`, `PUT`, `DELETE`).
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