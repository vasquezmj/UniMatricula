using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Data;
using ProyectoFinal.Models;
using ProyectoFinal.Models.ViewModels;

namespace ProyectoFinal.Controllers;

/// <summary>Portal del rol Docente: cátedra asignada y consulta asíncrona de nóminas de estudiantes.</summary>
[Authorize(Policy = "SoloDocente")]
[Route("Docente")]
public class DocentePanelController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public DocentePanelController(UserManager<ApplicationUser> userManager, ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        var email = user?.Email ?? User.Identity?.Name ?? string.Empty;

        var docente = await _db.Docentes
            .FirstOrDefaultAsync(d => d.Correo == email);

        var periodo = await _db.PeriodosLectivos.FirstOrDefaultAsync(p => p.Activo);

        var cursos = docente == null
            ? new List<DocenteCursoItemViewModel>()
            : await _db.Cursos
                .Where(c => c.DocenteId == docente.Id)
                .OrderBy(c => c.Codigo)
                .Select(c => new DocenteCursoItemViewModel
                {
                    Id = c.Id,
                    Codigo = c.Codigo,
                    Nombre = c.Nombre,
                    Creditos = c.Creditos,
                    Tipo = c.Tipo,
                    CuposTotales = c.Cupos,
                    Inscritos = c.Matriculas.Count
                })
                .ToListAsync();

        var vm = new DocentePanelViewModel
        {
            NombreDocente = docente?.Nombre ?? user?.NombreCompleto ?? "Docente",
            Correo = email,
            Especialidad = docente?.Especialidad ?? "Docencia Universitaria",
            Periodo = periodo?.Codigo ?? "III-2026",
            CursosAsignados = cursos
        };

        return View(vm);
    }

    [HttpGet("NominaJson/{cursoId:int}")]
    public async Task<IActionResult> NominaJson(int cursoId)
    {
        var user = await _userManager.GetUserAsync(User);
        var email = user?.Email ?? User.Identity?.Name ?? string.Empty;

        var docente = await _db.Docentes.FirstOrDefaultAsync(d => d.Correo == email);
        if (docente == null) return NotFound();

        var curso = await _db.Cursos
            .Include(c => c.Matriculas)
                .ThenInclude(m => m.Estudiante)
                    .ThenInclude(e => e!.Carrera)
            .FirstOrDefaultAsync(c => c.Id == cursoId && c.DocenteId == docente.Id);

        if (curso == null) return NotFound();

        var estudiantes = curso.Matriculas
            .OrderBy(m => m.Estudiante?.Apellidos)
            .ThenBy(m => m.Estudiante?.Nombre)
            .Select(m => new
            {
                cedula = m.Estudiante?.Cedula ?? "",
                nombre = m.Estudiante?.NombreCompleto ?? "Estudiante",
                correo = m.Estudiante?.Email ?? "",
                carrera = m.Estudiante?.Carrera?.Nombre ?? "Sin carrera",
                fecha = m.FechaMatricula.ToString("dd/MM/yyyy")
            })
            .ToList();

        return Json(new
        {
            cursoId = curso.Id,
            codigo = curso.Codigo,
            nombre = curso.Nombre,
            creditos = curso.Creditos,
            cupos = curso.Cupos,
            inscritos = estudiantes.Count,
            estudiantes
        });
    }
}
