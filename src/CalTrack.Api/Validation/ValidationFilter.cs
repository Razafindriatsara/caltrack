using FluentValidation;

namespace CalTrack.Api.Validation;

/// <summary>
/// Ein Endpoint-Filter läuft VOR dem eigentlichen Endpunkt.
/// Dieser prüft die Anfrage mit dem passenden FluentValidation-Validator.
/// Ist etwas falsch, kommt sofort HTTP 400 mit allen Fehlern zurück. Der Endpunkt läuft dann gar nicht.
///
/// Beispiel einer Antwort:
/// { "title": "Eingaben ungültig", "status": 400,
///   "errors": { "Name": ["Die Bezeichnung ist Pflicht."] } }
/// </summary>
/// <typeparam name="T">Art der Anfrage, zum Beispiel CreateDeviceRequest.</typeparam>
internal sealed class ValidationFilter<T> : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        // Unter den Parametern des Endpunkts den mit dem Typ T suchen.
        var request = context.Arguments.OfType<T>().FirstOrDefault();

        if (request is not null)
        {
            // Den Validator pro Anfrage aus dem DI-Container holen.
            var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<T>>();
            var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);

            if (!result.IsValid)
            {
                // ToDictionary(): { Feldname: [Fehlermeldungen] }
                return Results.ValidationProblem(result.ToDictionary(), title: "Eingaben ungültig");
            }
        }

        // Alles in Ordnung: weiter zum Endpunkt.
        return await next(context);
    }
}

/// <summary>
/// Kurzschreibweise, damit an jedem Endpunkt nur .WithValidation&lt;T&gt;() steht.
/// </summary>
internal static class ValidationExtensions
{
    public static RouteHandlerBuilder WithValidation<T>(this RouteHandlerBuilder builder) =>
        builder
            .AddEndpointFilter<ValidationFilter<T>>()
            .ProducesValidationProblem();
}
