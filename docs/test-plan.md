# План тестирования — АС «Сказочный берег» (АС-БРОНЬ)

## Таблица 1 — Реестр тест-кейсов (Unit и API)

| ID | Тип | Сущность / Эндпоинт | Сценарий | Входные данные | Ожидаемый результат | Статус |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| T-01 | Unit | `BookingCalculator` | Расчёт итоговой цены дома в сутки | Дом 5000, Категория 1000, Зона 500 | `6500.00` | Pass |
| T-02 | Unit | `BookingCalculator` | Расчёт суточной цены при нулевой надбавке | Дом 4000, Категория 0, Зона 0 | `4000.00` | Pass |
| T-03 | Unit | `BookingCalculator` | Ошибка при отрицательной цене дома | Дом -100, Категория 1000, Зона 500 | `ArgumentException` | Pass |
| T-04 | Unit | `BookingCalculator` | Граница длительности: 1 сутки | `2026-08-01` → `2026-08-02` | `1` день | Pass |
| T-05 | Unit | `BookingCalculator` | Граница длительности: дата выезда равна дате заезда | `2026-08-01` → `2026-08-01` | `ArgumentException` | Pass |
| T-06 | Unit | `BookingCalculator` | Расчёт суммы залога (30% от стоимости проживания) | Тариф 6500/сут., 4 суток | `7800.00` | Pass |
| T-07 | Unit | `BookingCalculator` | Бизнес-правило: подтвердить можно только `Pending` | Статус `"Pending"` / `"Cancelled"` | `true` / `false` | Pass |
| T-08 | Unit | `BookingCalculator` | Бизнес-правило: возврат залога только при `Confirmed` | Статус `"Confirmed"` / `"Pending"` | `true` / `false` | Pass |
| T-09 | API | `POST /api/categories` | Создание категории администратором | Валидный JSON + JWT `Admin` | `201 Created`, `id > 0` | Pass |
| T-10 | API | `POST /api/categories` | Ошибка валидации (пустое название и цена < 0) | `categoryName=""`, `categoryPrice=-50` + JWT `Admin` | `400 Bad Request` | Pass |
| T-11 | API | `POST /api/categories` | Запрос без авторизации | Валидный JSON без заголовка `Authorization` | `401 Unauthorized` | Pass |
| T-12 | API | `POST /api/categories` | Попытка создания под чужой ролью | Валидный JSON + JWT `Client` | `403 Forbidden` | Pass |
| T-13 | API | `GET /api/houses/9999` | Запрос несуществующего дома | `id = 9999` | `404 Not Found` | Pass |
| T-14 | API | `PUT` и `DELETE /api/categories/{id}` | Обновление и удаление категории | Валидный JSON / ID + JWT `Admin` | `200 OK` и `204 No Content` | Pass |
| T-15 | API | `POST /api/bookings` | Конфликт при бронировании занятого дома на те же даты | Пересекающиеся даты + JWT `Client` | `409 Conflict` | Pass |
| T-16 | API | `GET /api/reports/bookings-summary` | Получение статистики броней по категориям | `from=2026-08-01`, `to=2026-08-31` + JWT `Manager` | `200 OK`, расчёт `COUNT`, `SUM`, `AVG` | Pass |