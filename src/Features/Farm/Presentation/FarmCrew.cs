#nullable disable
namespace Worldloom.Features.Farm.Presentation;

/// <summary>Poner a trabajar a tus criaturas y a tu gente desde los menús (`granja.md` §9.2).</summary>
public partial class FarmController
{
    /// <summary>Manda una del grupo al establo (`CreatureController`).</summary>
    public System.Func<Companion, bool> SendToStable;

    /// <summary>Cuántos trabajan para ti: los del establo (si hay uno) y la gente.</summary>
    public long WorkerCount => (StableBase?.Invoke() is null ? 0 : Party?.Invoke()?.Stable.Length ?? 0) + _state.Hands.Length;

    static string TaskOf(string task) => task == HelperTask.All ? "hace de todo" : task == HelperTask.Rest ? "descansa" : HelperJobs.Label(task).ToLowerInvariant();

    void GiveTask(Companion c, string task)
    {
        long seed = c.Genome.Seed;
        if (task == HelperTask.All) _tasks.Remove(seed); else _tasks[seed] = task;
        _targets.RemoveOrNull($"c:{seed}");
        _savePlayer();
        Camp.Revision.Value++;
    }

    /// <summary>Quién puede atender una estación de la base [@base].</summary>
    public CrewInfo CrewOf(StationOfRecipes station, long @base)
    {
        var job = CrewWords.JobOf(station);
        var l = new DartList<CrewMember>();
        var home = StableBase?.Invoke();
        bool stable = home is not null && home.Id == @base;
        if (job is not null)
        {
            if (stable && Party?.Invoke() is { } p)
            {
                foreach (var c in p.Stable)
                {
                    if (!JobsOf(c).Contains(job)) continue;
                    var task = _tasks[c.Genome.Seed] ?? HelperTask.All;
                    bool on = task == job.EnumName;
                    l.Add(new CrewMember(c.Name, on ? null : TaskOf(task), on ? null : () => GiveTask(c, job.EnumName)));
                }
                foreach (var c in p.Party)
                {
                    if (!JobsOf(c).Contains(job)) continue;
                    l.Add(new CrewMember(c.Name, "va contigo", () => { if (SendToStable(c)) GiveTask(c, job.EnumName); }));
                }
            }
            foreach (var h in _state.HandsAt(@base))
            {
                if (!h.Skills.Contains(job)) continue;
                bool on = h.Task_ == job.EnumName;
                l.Add(new CrewMember(h.Name, on ? null : TaskOf(h.Task_), on ? null : () =>
                {
                    _request(new DartMap<string, object> { { "k", "tarea" }, { "h", h.Id }, { "ta", job.EnumName } });
                    Camp.Revision.Value++;
                }));
            }
        }
        return new CrewInfo(l, l.IsEmpty ? CrewWords.Missing(job, stable) : null);
    }

    /// <summary>El trabajo de [c], para su ficha.</summary>
    public PalWork WorkOf(Companion c)
    {
        var jobs = JobsOf(c);
        var knows = new DartList<string>();
        foreach (var d in HelperJobs.Describe(jobs)) knows.Add($"{d.Job}: {char.ToLowerInvariant(d.Base[0])}{d.Base[1..]}");
        var tasks = new DartList<(string Id, string Label)>();
        foreach (var t in HelperJobs.Cycle(jobs)) tasks.Add((t, HelperJobs.Label(t)));
        bool living = Party?.Invoke()?.Stable.Contains(c) ?? false;
        return new PalWork(StableBase?.Invoke()?.Name, living, knows, tasks, _tasks[c.Genome.Seed] ?? HelperTask.All, () => SendToStable(c), t => GiveTask(c, t));
    }
}
