using Microsoft.AspNetCore.Mvc;

namespace ProyectoFinal.ViewComponents;

public record KpiCardItem(string Valor, string Etiqueta);

/// <summary>Custom Widget 2: Cuadrícula reutilizable de tarjetas de indicadores KPI académicos.</summary>
public class IndicadoresKpiViewComponent : ViewComponent
{
    public IViewComponentResult Invoke(IEnumerable<KpiCardItem> items)
    {
        return View(items.ToList());
    }
}
