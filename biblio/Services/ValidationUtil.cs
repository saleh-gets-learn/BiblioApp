using System;
using System.Text.RegularExpressions;
using BiblioApp.Exceptions;
using BiblioApp.Models;

namespace BiblioApp.Services;

/// <summary>
/// Règles de validation des champs métier (identiques à biblio-java).
/// </summary>
public static class ValidationUtil
{
    private static readonly Regex EmailRegex =
        new(@"^[A-Za-z0-9+_.-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$", RegexOptions.Compiled);

    public static void ValiderLivre(Livre livre)
    {
        if (livre == null)
            throw new BiblioException("Les données du livre sont manquantes.");
        if (string.IsNullOrWhiteSpace(livre.Titre))
            throw new BiblioException("Le titre du livre est obligatoire.");
        if (string.IsNullOrWhiteSpace(livre.Auteur))
            throw new BiblioException("L'auteur du livre est obligatoire.");
        if (string.IsNullOrWhiteSpace(livre.Isbn))
            throw new BiblioException("L'ISBN du livre ne peut pas être vide.");

        int anneeCourante = DateTime.Now.Year;
        if (livre.Annee < 1450 || livre.Annee > anneeCourante)
            throw new BiblioException($"L'année de publication doit être comprise entre 1450 et {anneeCourante}.");
        if (livre.Quantite < 1)
            throw new BiblioException("La quantité doit être supérieure ou égale à 1.");
    }

    public static void ValiderMembre(Membre membre)
    {
        if (membre == null)
            throw new BiblioException("Les données du membre sont manquantes.");
        if (string.IsNullOrWhiteSpace(membre.Nom))
            throw new BiblioException("Le nom du membre est obligatoire.");
        if (string.IsNullOrWhiteSpace(membre.Email) || !EmailRegex.IsMatch(membre.Email.Trim()))
            throw new BiblioException("L'adresse email est invalide.");
    }
}
