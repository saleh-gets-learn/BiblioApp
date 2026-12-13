using System;

namespace BiblioApp.Exceptions;

/// <summary>
/// Exception métier personnalisée pour toutes les erreurs de gestion de bibliothèque.
/// </summary>
public class BiblioException : Exception
{
    public BiblioException(string message) : base(message)
    {
    }

    public BiblioException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
