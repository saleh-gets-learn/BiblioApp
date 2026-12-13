using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BiblioApp.Models;

[Table("Utilisateur")]
public class Utilisateur
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required]
    [Column("login")]
    public string Login { get; set; } = string.Empty;

    [Required]
    [Column("mot_de_passe_hash")]
    public string MotDePasseHash { get; set; } = string.Empty;
}
