using CalTrack.Application.Common;
using CalTrack.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CalTrack.Api.ErrorHandling;

/// <summary>
/// Fängt alle Fehler an einer zentralen Stelle ab und macht daraus eine einheitliche Antwort.
///
/// Das Antwortformat heißt "ProblemDetails" (RFC 9457). Beispiel:
/// { "status": 409, "title": "Konflikt", "detail": "Die Inventarnummer INV-0001 ist schon vergeben." }
///
/// So muss kein Endpunkt eigene try/catch-Blöcke schreiben.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Jeder Fehlerart einen Statuscode und eine Überschrift zuordnen.
        // "switch" mit "=>" prüft die Fälle von oben nach unten.
        var (status, title) = exception switch
        {
            DomainException => (StatusCodes.Status400BadRequest, "Regel verletzt"),
            NotFoundException => (StatusCodes.Status404NotFound, "Nicht gefunden"),
            ConflictException => (StatusCodes.Status409Conflict, "Konflikt"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Nicht erlaubt"),

            // 23505 ist der PostgreSQL-Code für "eindeutiger Wert schon vorhanden".
            // Passiert, wenn zwei Anfragen gleichzeitig dieselbe Inventarnummer anlegen.
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
                => (StatusCodes.Status409Conflict, "Konflikt"),

            // Der Aufrufer hat ungültiges JSON oder falsche Datentypen geschickt.
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "Ungültige Anfrage"),

            _ => (StatusCodes.Status500InternalServerError, "Unerwarteter Fehler")
        };

        // Bei 500 kennen wir die Ursache nicht. Darum ins Log schreiben
        // und dem Aufrufer keine internen Details zeigen.
        string detail;
        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unerwarteter Fehler bei {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
            detail = "Bitte später erneut versuchen.";
        }
        else if (exception is DbUpdateException)
        {
            detail = "Ein Eintrag mit diesen Werten existiert bereits.";
        }
        else if (exception is BadHttpRequestException)
        {
            // Die Originalmeldung ist Englisch und technisch. Wir geben eine verständliche zurück.
            detail = "Der Inhalt der Anfrage ist kein gültiges JSON oder enthält falsche Datentypen.";
        }
        else
        {
            detail = exception.Message;
        }

        httpContext.Response.StatusCode = status;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail
            }
        });
    }
}
