using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BiblioApp.Models;

[Table("Emprunt")]
public class Emprunt
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("livre_id")]
    public int LivreId { get; set; }

    [Column("membre_id")]
    public int MembreId { get; set; }

    [Required]
    [Column("date_emprunt")]
    public DateTime DateEmprunt { get; set; }

    [Required]
    [Column("date_retour_prevue")]
    public DateTime DateRetourPrevue { get; set; }

    [Column("date_retour")]
    public DateTime? DateRetour { get; set; }

    public bool EstRendu() => DateRetour.HasValue;

    public bool EstEnRetard() => !EstRendu() && DateTime.Today > DateRetourPrevue.Date;
}
