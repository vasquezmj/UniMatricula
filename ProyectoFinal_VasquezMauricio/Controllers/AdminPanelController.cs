using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Data;
using ProyectoFinal.Models.ViewModels;

namespace ProyectoFinal.Controllers;

/// <summary>Panel de administración con métricas globales y bitácora transaccional (HU-10, HU-16).</summary>
[Authorize(Policy = "SoloAdmin")]
[Route("Admin")]
public class AdminPanelController : Controller
{
    private readonly ApplicationDbContext _db;
    public AdminPanelController(ApplicationDbContext db) => _db = db;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var estudiantes = await (from u in _db.Users
                                 join ur in _db.UserRoles on u.Id equals ur.UserId
                                 join r in _db.Roles on ur.RoleId equals r.Id
                                 where r.Name == "Estudiante"
                                 select u.Id).CountAsync();

        var ultimas = await _db.Matriculas
            .Include(m => m.Estudiante)
            .Include(m => m.Curso)
            .OrderByDescending(m => m.FechaMatricula)
            .ThenByDescending(m => m.Id)
            .Take(6)
            .Select(m => new UltimaMatriculaViewModel
            {
                Estudiante = m.Estudiante != null ? (m.Estudiante.Nombre + " " + m.Estudiante.Apellidos).Trim() : "Estudiante",
                Curso = m.Curso != null ? m.Curso.Nombre : "Curso",
                Fecha = m.FechaMatricula
            })
            .ToListAsync();

        var transacciones = await _db.HistorialMatriculas
            .Include(h => h.Estudiante)
            .OrderByDescending(h => h.FechaRegistro)
            .ThenByDescending(h => h.Id)
            .Take(8)
            .Select(h => new HistorialItemViewModel
            {
                Estudiante = h.Estudiante != null ? (h.Estudiante.Nombre + " " + h.Estudiante.Apellidos).Trim() : "Usuario",
                Accion = h.Accion,
                Detalle = h.Detalle,
                Creditos = h.Creditos,
                Fecha = h.FechaRegistro
            })
            .ToListAsync();

        return View(new DashboardAdminViewModel
        {
            Estudiantes = estudiantes,
            Carreras = await _db.Carreras.CountAsync(),
            Cursos = await _db.Cursos.CountAsync(),
            Docentes = await _db.Docentes.CountAsync(),
            Matriculas = await _db.Matriculas.CountAsync(),
            TransaccionesBitacora = await _db.HistorialMatriculas.CountAsync(),
            UltimasMatriculas = ultimas,
            UltimasTransacciones = transacciones
        });
    }
}
