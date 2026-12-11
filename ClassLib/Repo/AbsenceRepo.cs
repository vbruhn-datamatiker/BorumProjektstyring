using ClassLib.Interface;
using ClassLib.Model;

namespace ClassLib.Repo;

public class AbsenceRepo : IAbsenceRepo
{
    private readonly BorumBygDBContext _context;

    public AbsenceRepo()
    {
        _context = new BorumBygDBContext();
    }

    public Absence Add(Absence entity)
    {
        entity.Date = entity.Date.Date;
        entity.Validate();
        _context.Absences.Add(entity);
        _context.SaveChanges();
        return entity;
    }

    public Absence Delete(int id)
    {
        var absence = GetById(id);
        _context.Absences.Remove(absence);
        _context.SaveChanges();
        return absence;
    }

    public List<Absence> GetAll() => _context.Absences.ToList();

    public Absence GetById(int id)
    {
        var absence = _context.Absences.Find(id);
        if (absence is null)
            throw new InvalidOperationException("Fravær ikke fundet.");

        return absence;
    }

    public List<Absence> GetForUserAndDateRange(int userId, DateTime from, DateTime toExclusive)
    {
        return _context.Absences
            .Where(absence => absence.UserId == userId &&
                absence.Date >= from.Date &&
                absence.Date < toExclusive.Date)
            .ToList();
    }

    public Absence? GetForUserAndDate(int userId, DateTime date)
    {
        var day = date.Date;
        return _context.Absences.FirstOrDefault(absence =>
            absence.UserId == userId && absence.Date == day);
    }

    public Absence Upsert(int userId, DateTime date, string type, string? description)
    {
        var day = date.Date;
        var absence = GetForUserAndDate(userId, day);
        var isNew = absence is null;

        absence ??= new Absence
        {
            UserId = userId,
            Date = day
        };

        absence.Date = day;
        absence.Discriminator = type;
        absence.Description = description;
        absence.Validate();

        if (isNew)
            _context.Absences.Add(absence);

        _context.SaveChanges();
        return absence;
    }

    public void DeleteForUserAndDate(int userId, DateTime date)
    {
        var absence = GetForUserAndDate(userId, date);
        if (absence is null)
            return;

        _context.Absences.Remove(absence);
        _context.SaveChanges();
    }

    public Absence Update(Absence entity, int id)
    {
        entity.Date = entity.Date.Date;
        entity.Validate();
        var absence = GetById(id);
        _context.Entry(absence).CurrentValues.SetValues(entity);
        _context.SaveChanges();
        return absence;
    }

    public List<Absence> GetAbsencesByProjectId(int projectId)
    {
        return _context.Absences
            .Where(a => a.User.Tasks.Any(t => t.ProjectId == projectId))
            .ToList();
    }


}
