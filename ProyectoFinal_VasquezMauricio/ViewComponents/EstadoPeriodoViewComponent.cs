using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoFinal.Data;

namespace ProyectoFinal.ViewComponents;

/// <summary>Custom Widget 1: Banner dinámico del periodo lectivo activo y estado de matrícula.</summary>
public class EstadoPeriodoViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _db;
    public EstadoPeriodoViewComponent(ApplicationDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var periodo = await _db.PeriodosLectivos.FirstOrDefaultAsync(p => p.Activo);
        return View(periodo);
    }
}
