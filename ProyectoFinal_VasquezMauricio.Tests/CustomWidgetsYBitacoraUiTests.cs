using System.Net;

namespace ProyectoFinal_VasquezMauricio.Tests;

public class CustomWidgetsYBitacoraUiTests
{
    [Fact]
    public async Task VistasEstudianteRenderizanLosTresCustomWidgets_DialogoNativoYBotonPdf()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "ana.mora@correo.com", "Estu123*");

        var inicioRes = await client.GetAsync("/Estudiante");
        Assert.Equal(HttpStatusCode.OK, inicioRes.StatusCode);
        var inicioHtml = await inicioRes.Content.ReadAsStringAsync();
        Assert.Contains("data-widget=\"estado-periodo\"", inicioHtml);
        Assert.Contains("data-widget=\"indicadores-kpi\"", inicioHtml);
        Assert.Contains("id=\"contenido-principal\"", inicioHtml);
        Assert.Contains("id=\"confirmDialog\"", inicioHtml);

        var carrerasRes = await client.GetAsync("/Carreras");
        Assert.Equal(HttpStatusCode.OK, carrerasRes.StatusCode);
        var carrerasHtml = await carrerasRes.Content.ReadAsStringAsync();
        Assert.Contains("data-widget=\"paginador\"", carrerasHtml);
        Assert.Contains("aria-current=\"page\"", carrerasHtml);

        var misCursosRes = await client.GetAsync("/Matricula/MisCursos");
        Assert.Equal(HttpStatusCode.OK, misCursosRes.StatusCode);
        var misCursosHtml = await misCursosRes.Content.ReadAsStringAsync();
        Assert.Contains("/Matricula/ComprobantePdf", misCursosHtml);
    }

    [Fact]
    public async Task PanelAdminMuestraBitacoraDeTransacciones_PaginadorYAccesoSwagger()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "admin@unimatricula.com", "Admin123*");

        var adminRes = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.OK, adminRes.StatusCode);
        var adminHtml = await adminRes.Content.ReadAsStringAsync();
        Assert.Contains("data-widget=\"indicadores-kpi\"", adminHtml);
        Assert.Contains("Bitácora de transacciones", adminHtml);
        Assert.Contains("/swagger", adminHtml);

        var cursosRes = await client.GetAsync("/Admin/Cursos");
        Assert.Equal(HttpStatusCode.OK, cursosRes.StatusCode);
        var cursosHtml = await cursosRes.Content.ReadAsStringAsync();
        Assert.Contains("data-widget=\"paginador\"", cursosHtml);
    }
}
