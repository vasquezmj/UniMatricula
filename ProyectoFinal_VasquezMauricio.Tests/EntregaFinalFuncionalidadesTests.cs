using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoFinal.Data;

namespace ProyectoFinal_VasquezMauricio.Tests;

public class EntregaFinalFuncionalidadesTests
{
    [Fact]
    public async Task DocenteIniciaSesionAccedeASuPortalYConsultaNominaAjaxDeSuCurso()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        // Login como docente semilla M. Vargas
        var token = await TestWebAppFactory.ExtractAntiForgeryTokenAsync(client, "/Account/Login");
        var loginRes = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Email"] = "mvargas@uni.edu",
            ["Password"] = "Profe123*",
            ["RememberMe"] = "false"
        }));

        Assert.Equal(HttpStatusCode.Redirect, loginRes.StatusCode);
        Assert.Equal("/Docente", loginRes.Headers.Location?.OriginalString);

        var portalRes = await client.GetAsync("/Docente");
        Assert.Equal(HttpStatusCode.OK, portalRes.StatusCode);
        var html = await portalRes.Content.ReadAsStringAsync();
        Assert.Contains("SIS-101", html);

        int sis101Id;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            sis101Id = (await db.Cursos.FirstAsync(c => c.Codigo == "SIS-101")).Id;
        }

        var nominaRes = await client.GetAsync($"/Docente/NominaJson/{sis101Id}");
        Assert.Equal(HttpStatusCode.OK, nominaRes.StatusCode);
        using var doc = JsonDocument.Parse(await nominaRes.Content.ReadAsStringAsync());
        var estudiantes = doc.RootElement.GetProperty("estudiantes").EnumerateArray().ToList();
        Assert.Contains(estudiantes, e => e.GetProperty("nombre").GetString()!.Contains("Ana Mora"));

        // Docente no puede entrar a /Admin
        var adminRes = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, adminRes.StatusCode);
        Assert.Contains("/Account/AccessDenied", adminRes.Headers.Location?.ToString() ?? "");
    }

    [Fact]
    public async Task DocenteNoPuedeConsultarNominaDeCursoAjeno()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "mvargas@uni.edu", "Profe123*");

        int sis120Id;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            sis120Id = (await db.Cursos.FirstAsync(c => c.Codigo == "SIS-120")).Id; // Asignado a C. Mena
        }

        var res = await client.GetAsync($"/Docente/NominaJson/{sis120Id}");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task EstudianteDescargaComprobanteMatriculaPdfValido_YRegistraAuditoria()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "ana.mora@correo.com", "Estu123*");

        var pdfRes = await client.GetAsync("/Matricula/ComprobantePdf");
        Assert.Equal(HttpStatusCode.OK, pdfRes.StatusCode);
        Assert.Equal("application/pdf", pdfRes.Content.Headers.ContentType?.MediaType);

        var bytes = await pdfRes.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 1000);
        var header = Encoding.ASCII.GetString(bytes, 0, 5);
        Assert.Equal("%PDF-", header);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var txComprobante = await db.HistorialMatriculas
            .FirstOrDefaultAsync(h => h.Accion == "Comprobante PDF" && h.Estudiante!.Email == "ana.mora@correo.com");
        Assert.NotNull(txComprobante);
    }

    [Fact]
    public async Task OpenApiYEndpointsCatalogoRest_RespondenJsonYInterfazSwagger()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        var openApiRes = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApiRes.StatusCode);
        var openApiJson = await openApiRes.Content.ReadAsStringAsync();
        Assert.Contains("/api/catalogo/carreras", openApiJson);

        var swaggerRes = await client.GetAsync("/swagger");
        Assert.Equal(HttpStatusCode.OK, swaggerRes.StatusCode);
        var swaggerHtml = await swaggerRes.Content.ReadAsStringAsync();
        Assert.Contains("SwaggerUIBundle", swaggerHtml);

        var carrerasRes = await client.GetAsync("/api/catalogo/carreras");
        Assert.Equal(HttpStatusCode.OK, carrerasRes.StatusCode);
        using var docCarreras = JsonDocument.Parse(await carrerasRes.Content.ReadAsStringAsync());
        Assert.True(docCarreras.RootElement.GetArrayLength() >= 8);

        var resumenRes = await client.GetAsync("/api/catalogo/resumen");
        Assert.Equal(HttpStatusCode.OK, resumenRes.StatusCode);
        using var docResumen = JsonDocument.Parse(await resumenRes.Content.ReadAsStringAsync());
        Assert.Equal("III-2026", docResumen.RootElement.GetProperty("periodoActivo").GetString());
    }
}
