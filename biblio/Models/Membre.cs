using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BiblioApp.Models;

[Table("Membre")]
public class Membre
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("nom")]
    public string Nom { get; set; } = string.Empty;

    [Required]
    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Column("telephone")]
    public string Telephone { get; set; } = string.Empty;

    public override string ToString() => $"{Nom} ({Email})";
}
