using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProyectoFinal.Data;

namespace ProyectoFinal_VasquezMauricio.Tests;

public class TransaccionesModeloTests
{
    [Fact]
    public async Task BaseDeDatosInicializaOchoTablasDeDominio_PeriodoActivoYSemillaPaginable()
    {
        await using var factory = new TestWebAppFactory();
        _ = factory.CreateCookieClient(); // Dispara Program.cs y DbInitializer

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var periodoActivo = await db.PeriodosLectivos.FirstOrDefaultAsync(p => p.Activo);
        Assert.NotNull(periodoActivo);
        Assert.Equal("III-2026", periodoActivo!.Codigo);

        // Al menos 8 carreras (>6 por página) y 12 cursos (>5 por página) para paginación activa inmediata
        Assert.True(await db.Carreras.CountAsync() >= 8);
        Assert.True(await db.Cursos.CountAsync() >= 12);
        Assert.NotEmpty(await db.HistorialMatriculas.ToListAsync());
    }

    [Fact]
    public async Task ConfirmarYRetirarMatricula_RegistraTransaccionesAuditablesEnHistorial()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateCookieClient();

        await TestWebAppFactory.LoginAsync(client, "ana.mora@correo.com", "Estu123*");

        int sis110Id;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            sis110Id = (await db.Cursos.FirstAsync(c => c.Codigo == "SIS-110")).Id;
        }

        // 1. Matricular SIS-110 (3 créditos)
        var tokenMatricula = await TestWebAppFactory.ExtractAntiForgeryTokenAsync(client, "/Matricula");
        var resConfirmar = await client.PostAsync("/Matricula/Confirmar", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = tokenMatricula,
            ["cursoIds"] = sis110Id.ToString()
        }));
        Assert.Equal(HttpStatusCode.Redirect, resConfirmar.StatusCode);
        Assert.Equal("/Matricula/MisCursos", resConfirmar.Headers.Location?.OriginalString);

        int matriculaId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var matricula = await db.Matriculas
                .Include(m => m.Estudiante)
                .FirstAsync(m => m.CursoId == sis110Id && m.Estudiante!.Email == "ana.mora@correo.com");
            Assert.NotNull(matricula.PeriodoLectivoId);
            matriculaId = matricula.Id;

            var txInscripcion = await db.HistorialMatriculas
                .FirstOrDefaultAsync(h => h.CursoId == sis110Id && h.Accion == "Inscripción" && h.Estudiante!.Email == "ana.mora@correo.com");
            Assert.NotNull(txInscripcion);
            Assert.Equal(3, txInscripcion!.Creditos);
            Assert.Equal("III-2026", txInscripcion.PeriodoCodigo);
        }

        // 2. Retirar SIS-110
        var tokenMisCursos = await TestWebAppFactory.ExtractAntiForgeryTokenAsync(client, "/Matricula/MisCursos");
        var resRetirar = await client.PostAsync($"/Matricula/Retirar/{matriculaId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = tokenMisCursos
        }));
        Assert.Equal(HttpStatusCode.Redirect, resRetirar.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var txRetiro = await db.HistorialMatriculas
                .FirstOrDefaultAsync(h => h.CursoId == sis110Id && h.Accion == "Retiro" && h.Estudiante!.Email == "ana.mora@correo.com");
            Assert.NotNull(txRetiro);
            Assert.Equal(3, txRetiro!.Creditos);
        }
    }
}
