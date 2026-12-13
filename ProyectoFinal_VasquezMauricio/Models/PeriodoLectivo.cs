using System.ComponentModel.DataAnnotations;

namespace ProyectoFinal.Models;

/// <summary>Periodo académico lectivo que controla la vigencia de matrícula.</summary>
public class PeriodoLectivo
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    public DateTime FechaInicioMatricula { get; set; }
    public DateTime FechaCierreMatricula { get; set; }
    public bool Activo { get; set; }

    public ICollection<Matricula> Matriculas { get; set; } = new List<Matricula>();
}
