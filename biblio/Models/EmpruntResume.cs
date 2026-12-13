namespace BiblioApp.Models;

public sealed class EmpruntResume
{
    public int Id { get; init; }
    public string Livre { get; init; } = string.Empty;
    public string Membre { get; init; } = string.Empty;
    public DateTime DateEmprunt { get; init; }
    public DateTime DateRetourPrevue { get; init; }
    public DateTime? DateRetour { get; init; }
    public string Statut { get; init; } = string.Empty;
}
