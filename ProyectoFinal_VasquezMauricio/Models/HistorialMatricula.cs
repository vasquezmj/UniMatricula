using System.ComponentModel.DataAnnotations;

namespace ProyectoFinal.Models;

/// <summary>Bitácora transaccional auditable de inscripciones, retiros y comprobantes.</summary>
public class HistorialMatricula
{
    public int Id { get; set; }

    [Required]
    public string EstudianteId { get; set; } = string.Empty;
    public ApplicationUser? Estudiante { get; set; }

    public int? CursoId { get; set; }
    public Curso? Curso { get; set; }

    [Required, StringLength(20)]
    public string PeriodoCodigo { get; set; } = "III-2026";

    [Required, StringLength(40)]
    public string Accion { get; set; } = string.Empty;

    public int Creditos { get; set; }

    [StringLength(300)]
    public string Detalle { get; set; } = string.Empty;

    public DateTime FechaRegistro { get; set; } = DateTime.Now;
}
