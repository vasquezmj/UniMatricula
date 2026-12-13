using Microsoft.AspNetCore.Mvc;

namespace ProyectoFinal.ViewComponents;

public class PaginadorModel
{
    public int PaginaActual { get; init; } = 1;
    public int TotalPaginas { get; init; } = 1;
    public string AriaLabel { get; init; } = "Paginación";
    public string Accion { get; init; } = "Index";
    public Dictionary<string, string?> ParametrosRuta { get; init; } = new();
}

/// <summary>Custom Widget 3: Paginador accesible reutilizable que conserva filtros activos.</summary>
public class PaginadorViewComponent : ViewComponent
{
    public IViewComponentResult Invoke(
        int paginaActual,
        int totalPaginas,
        string ariaLabel = "Paginación",
        string accion = "Index",
        Dictionary<string, string?>? parametrosRuta = null)
    {
        return View(new PaginadorModel
        {
            PaginaActual = paginaActual,
            TotalPaginas = totalPaginas,
            AriaLabel = ariaLabel,
            Accion = accion,
            ParametrosRuta = parametrosRuta ?? new Dictionary<string, string?>()
        });
    }
}
