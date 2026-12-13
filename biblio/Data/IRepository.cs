using System.Collections.Generic;

namespace BiblioApp.Data;

/// <summary>
/// Interface Repository générique (équivalent C# de GenericDao&lt;T, ID&gt;).
/// </summary>
public interface IRepository<T> where T : class
{
    T? FindById(int id);
    List<T> FindAll();
    T Save(T entity);
    void Update(T entity);
    void Delete(int id);
}
