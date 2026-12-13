using System.Net;
using System.Text.Json;

namespace ProyectoFinal_VasquezMauricio.Tests;

public class BaselineAvance2Tests
{
    [Fact]
    public async Task EstudianteNoPuedeAccederAPanelAdmin_RecibeAccesoDenegado()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "ana.mora@correo.com", "Estu123*");

        var adminRes = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, adminRes.StatusCode);
        Assert.Contains("/Account/AccessDenied", adminRes.Headers.Location?.ToString() ?? "");
    }

    [Fact]
    public async Task FiltroAjaxMatricula_FiltraPorCreditosYTipoSinRecargar()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "ana.mora@correo.com", "Estu123*");

        using var req = new HttpRequestMessage(HttpMethod.Get, "/Matricula?creditos=2&tipo=Electivo");
        req.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var res = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await res.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var items = doc.RootElement.EnumerateArray().ToList();

        Assert.NotEmpty(items);
        Assert.All(items, item =>
        {
            Assert.Equal(2, item.GetProperty("creditos").GetInt32());
            Assert.Equal("Electivo", item.GetProperty("tipo").GetString());
        });
    }

    [Fact]
    public async Task MatriculaRechazaCursoSinCuposDisponibles()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "ana.mora@correo.com", "Estu123*");

        // Obtener el id de SIS-160 (Ética profesional, 0 cupos en datos semilla)
        using var reqAjax = new HttpRequestMessage(HttpMethod.Get, "/Matricula?q=SIS-160");
        reqAjax.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var ajaxRes = await client.SendAsync(reqAjax);
        using var doc = JsonDocument.Parse(await ajaxRes.Content.ReadAsStringAsync());
        var sis160Id = doc.RootElement[0].GetProperty("id").GetInt32();

        var token = await TestWebAppFactory.ExtractAntiForgeryTokenAsync(client, "/Matricula");
        var postRes = await client.PostAsync("/Matricula/Confirmar", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["cursoIds"] = sis160Id.ToString()
        }));

        // Debe redirigir de vuelta a /Matricula (no a /Matricula/MisCursos) porque cupos = 0
        Assert.Equal(HttpStatusCode.Redirect, postRes.StatusCode);
        Assert.Equal("/Matricula", postRes.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task AdminNoPuedeEliminarCarreraConEstudiantesAsociados_ViaAjax()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "admin@unimatricula.com", "Admin123*");

        var listaRes = await client.GetAsync("/Admin/Carreras/ListaJson");
        using var doc = JsonDocument.Parse(await listaRes.Content.ReadAsStringAsync());
        var sistemasId = doc.RootElement.EnumerateArray()
            .First(x => x.GetProperty("nombre").GetString()!.Contains("Sistemas"))
            .GetProperty("id").GetInt32();

        var token = await TestWebAppFactory.ExtractAntiForgeryTokenAsync(client, "/Admin/Carreras");
        var delRes = await client.PostAsync($"/Admin/Carreras/EliminarAjax/{sistemasId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.BadRequest, delRes.StatusCode);
    }
}
