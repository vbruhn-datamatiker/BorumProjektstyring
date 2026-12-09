using ClassLib.Model;

namespace ClassLib.Interface;

public interface IAbsenceRepo : IRepo<Absence>
{
    List<Absence> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive);
    Absence? GetForUserAndDate(int userId, DateTime date);
    Absence Upsert(int userId, DateTime date, string type, string? description);
    void DeleteForUserAndDate(int userId, DateTime date);

    List<Absence> GetAbsencesByProjectId(int projectId);

   
}
