using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CalTrack.Api.OpenApi;

/// <summary>
/// Trägt in die API-Beschreibung ein, dass die API ein Bearer-Token erwartet.
/// Dadurch zeigt Scalar ein Feld "Authentication", in das man das Token aus /api/auth/login einfügt.
/// </summary>
internal sealed class BearerSecurityTransformer : IOpenApiDocumentTransformer
{
    private const string SchemeName = "Bearer";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Token aus POST /api/auth/login (Feld accessToken)."
        };

        // Für alle Endpunkte gilt: Bearer-Token mitschicken.
        // Ausnahmen wie /health und /api/auth/login funktionieren trotzdem ohne.
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeName, document)] = []
        });

        return Task.CompletedTask;
    }
}
