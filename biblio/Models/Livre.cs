using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BiblioApp.Models;

[Table("Livre")]
public class Livre
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("titre")]
    public string Titre { get; set; } = string.Empty;

    [Required]
    [Column("auteur")]
    public string Auteur { get; set; } = string.Empty;

    [Column("isbn")]
    public string Isbn { get; set; } = string.Empty;

    [Column("annee")]
    public int Annee { get; set; }

    [Column("quantite")]
    public int Quantite { get; set; } = 1;

    public override string ToString() => $"{Titre} — {Auteur} ({Isbn})";
}
