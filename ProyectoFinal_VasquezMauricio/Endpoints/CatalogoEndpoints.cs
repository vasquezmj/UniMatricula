using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Data;

namespace ProyectoFinal.Endpoints;

/// <summary>Endpoints REST públicos de consulta académica documentados con OpenAPI y Swagger UI.</summary>
public static class CatalogoEndpoints
{
    public static void MapCatalogoApi(this WebApplication app)
    {
        var grupo = app.MapGroup("/api/catalogo").WithTags("Catálogo Académico");

        grupo.MapGet("/carreras", async (ApplicationDbContext db) =>
        {
            var carreras = await db.Carreras
                .Where(c => c.Activa)
                .OrderBy(c => c.Nombre)
                .Select(c => new
                {
                    id = c.Id,
                    nombre = c.Nombre,
                    descripcion = c.Descripcion,
                    cantidadCursos = c.CarreraCursos.Count
                })
                .ToListAsync();
            return Results.Ok(carreras);
        })
        .WithSummary("Lista las carreras universitarias activas con su total de cursos asociados.");

        grupo.MapGet("/cursos", async (ApplicationDbContext db, int? carreraId, int? creditos, string? tipo, string? q) =>
        {
            var query = db.Cursos.AsQueryable();

            if (carreraId.HasValue)
                query = query.Where(c => c.CarreraCursos.Any(cc => cc.CarreraId == carreraId.Value));
            if (creditos.HasValue)
                query = query.Where(c => c.Creditos == creditos.Value);
            if (!string.IsNullOrWhiteSpace(tipo))
                query = query.Where(c => c.Tipo == tipo);
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(c => c.Nombre.Contains(q) || c.Codigo.Contains(q));

            var cursos = await query
                .OrderBy(c => c.Codigo)
                .Select(c => new
                {
                    id = c.Id,
                    codigo = c.Codigo,
                    nombre = c.Nombre,
                    creditos = c.Creditos,
                    tipo = c.Tipo,
                    docente = c.Docente != null ? c.Docente.Nombre : "Por asignar",
                    cuposTotales = c.Cupos,
                    cuposDisponibles = Math.Max(0, c.Cupos - c.Matriculas.Count)
                })
                .ToListAsync();

            return Results.Ok(cursos);
        })
        .WithSummary("Consulta y filtra el catálogo de cursos por carrera, créditos, tipo o texto.");

        grupo.MapGet("/resumen", async (ApplicationDbContext db) =>
        {
            var periodo = await db.PeriodosLectivos.FirstOrDefaultAsync(p => p.Activo);
            return Results.Ok(new
            {
                periodoActivo = periodo?.Codigo ?? "III-2026",
                nombrePeriodo = periodo?.Nombre ?? "Tercer Cuatrimestre 2026",
                carrerasActivas = await db.Carreras.CountAsync(c => c.Activa),
                cursosRegistrados = await db.Cursos.CountAsync(),
                docentesRegistrados = await db.Docentes.CountAsync(),
                matriculasActivas = await db.Matriculas.CountAsync(),
                transaccionesAuditadas = await db.HistorialMatriculas.CountAsync()
            });
        })
        .WithSummary("Obtiene indicadores globales del periodo lectivo activo y estadísticas del sistema.");

        // Interfaz interactiva Swagger UI conectada al documento OpenAPI nativo (/openapi/v1.json)
        app.MapGet("/swagger", () => Results.Content("""
            <!DOCTYPE html>
            <html lang="es">
            <head>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1" />
                <title>Swagger UI · API UniMatrícula</title>
                <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/swagger-ui/5.18.2/swagger-ui.min.css" />
                <style>
                    body { margin: 0; background: #F4F6FB; }
                    .topbar-uni { background: #1F2A5A; color: #fff; padding: 0.75rem 1.5rem; font-family: system-ui, sans-serif; display: flex; justify-content: space-between; align-items: center; }
                    .topbar-uni a { color: #F2A900; text-decoration: none; font-weight: 600; }
                </style>
            </head>
            <body>
                <header class="topbar-uni">
                    <div><strong>UniMatrícula</strong> · Documentación Interactiva OpenAPI / Swagger</div>
                    <a href="/">← Volver al sistema</a>
                </header>
                <div id="swagger-ui"></div>
                <script src="https://cdnjs.cloudflare.com/ajax/libs/swagger-ui/5.18.2/swagger-ui-bundle.min.js"></script>
                <script>
                    window.onload = () => {
                        window.ui = SwaggerUIBundle({
                            url: '/openapi/v1.json',
                            dom_id: '#swagger-ui',
                            deepLinking: true
                        });
                    };
                </script>
            </body>
            </html>
            """, "text/html; charset=utf-8"))
            .ExcludeFromDescription();
    }
}
