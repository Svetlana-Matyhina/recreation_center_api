using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;

namespace RecreationCenter.Api.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = MapException(exception);

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    private static (int StatusCode, string Title, string Detail) MapException(Exception ex)
    {
        var mysqlEx = FindMySqlException(ex);

        if (mysqlEx is not null)
        {
            // 1062 — Duplicate entry (нарушение уникальности в MySQL)
            if (mysqlEx.Number == 1062)
                return (StatusCodes.Status409Conflict, "Конфликт данных", "Запись с такими уникальными данными уже существует.");

            // 1451 / 1452 — Ошибка внешнего ключа (удаление используемой записи или неверный ID ссылки)
            if (mysqlEx.Number is 1451 or 1452)
                return (StatusCodes.Status409Conflict, "Нарушение целостности связей", "Операция невозможна, так как запись связана с другими данными.");

            // 1042, 1045, 2002, 2003 — Сервер БД недоступен или отклонил подключение
            if (mysqlEx.Number is 1042 or 1045 or 2002 or 2003)
                return (StatusCodes.Status503ServiceUnavailable, "База данных недоступна", "Не удалось подключиться к серверу базы данных.");
        }

        if (ex is DbUpdateConcurrencyException)
            return (StatusCodes.Status409Conflict, "Конфликт обновления", "Данные были изменены другим пользователем.");

        return (StatusCodes.Status500InternalServerError, "Внутренняя ошибка сервера", "Произошла непредвиденная ошибка при обработке запроса.");
    }

    private static MySqlException? FindMySqlException(Exception? ex)
    {
        while (ex is not null)
        {
            if (ex is MySqlException mysqlEx) return mysqlEx;
            ex = ex.InnerException;
        }
        return null;
    }
}