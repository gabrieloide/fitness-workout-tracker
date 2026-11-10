using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Workout_Tracker;

// Uso:  dotnet run -c Release --project Bench
// Lee la cadena de conexion del appsettings.json de la API (no la copia a ningun sitio).
// Mide la consulta de la lista paginada dentro del proceso, sin HTTP ni JSON.

const string BenchEmail = "bench_user@test.local";
const int PageSize = 50;
const int Rounds = 8;            // cada variante se mide en 8 rondas alternadas
const int ItersPerRound = 500;   // 500 consultas por ronda
const int Warmup = 300;

var appsettings = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Workout Tracker", "appsettings.json"));
using var doc = JsonDocument.Parse(File.ReadAllText(appsettings));
var connectionString = doc.RootElement.GetProperty("ConnectionStrings").GetProperty("DefaultConnection").GetString()!;

var options = new DbContextOptionsBuilder<WorkoutTrackerDb>()
    .UseNpgsql(connectionString)
    .Options;

int userId;
await using (var db = new WorkoutTrackerDb(options))
{
    userId = await db.Users.Where(u => u.Email == BenchEmail).Select(u => u.Id).FirstAsync();
}
Console.WriteLine($"Usuario de benchmark: id {userId}, pageSize {PageSize}\n");

// ---------------------------------------------------------------------------
// VARIANTES. Cada una recibe un DbContext nuevo (como una peticion real) y
// devuelve cuantas filas trajo, para comprobar que todas hacen lo mismo.
// ---------------------------------------------------------------------------
// La consulta compilada se crea UNA vez, aqui, antes de medir (como un campo static readonly).
var CompiledList = EF.CompileAsyncQuery(
    (WorkoutTrackerDb db, int uid, int cursor, int take) =>
        db.Workouts
          .Where(w => w.userId == uid && w.Id > cursor)
          .OrderBy(w => w.Id)
          .Take(take));

var variants = new List<(string Name, Func<WorkoutTrackerDb, Task<int>> Run)>
{
    ("LINQ normal", async db =>
    {
        var list = await db.Workouts
            .Where(w => w.userId == userId)
            .OrderBy(w => w.Id)
            .Take(PageSize + 1)
            .ToListAsync();
        return list.Count;
    }),

    // Misma expresion que _listWorkouts de WorkoutEnpoints.cs (esta copiada porque aquel campo es private).
    ("Compilada", async db =>
    {
        var list = new List<Workout_Tracker.Models.Workouts>();
        await foreach (var w in CompiledList(db, userId, 0, PageSize + 1))
            list.Add(w);
        return list.Count;
    }),
};

// Comprobacion: todas deben devolver lo mismo.
foreach (var (name, run) in variants)
{
    await using var db = new WorkoutTrackerDb(options);
    Console.WriteLine($"  {name}: {await run(db)} filas");
}
Console.WriteLine();

// Calentamiento: JIT, cache de EF Core, conexiones del pool.
foreach (var (_, run) in variants)
    for (int i = 0; i < Warmup; i++) { await using var db = new WorkoutTrackerDb(options); await run(db); }

// Rondas alternadas (A, B, A, B...) para que una deriva de la maquina no favorezca a una variante.
var samples = variants.ToDictionary(v => v.Name, _ => new List<double>());
for (int r = 0; r < Rounds; r++)
{
    foreach (var (name, run) in variants)
    {
        for (int i = 0; i < ItersPerRound; i++)
        {
            var t0 = Stopwatch.GetTimestamp();
            await using var db = new WorkoutTrackerDb(options);
            await run(db);
            samples[name].Add(Stopwatch.GetElapsedTime(t0).TotalMilliseconds);
        }
    }
}

Console.WriteLine($"{"Variante",-14} {"mediana",9} {"media",9} {"p95",9} {"min",9}   (ms por consulta, n={Rounds * ItersPerRound})");
foreach (var (name, _) in variants)
{
    var s = samples[name]; s.Sort();
    Console.WriteLine($"{name,-14} {s[s.Count / 2],9:F3} {s.Average(),9:F3} {s[(int)(s.Count * 0.95)],9:F3} {s[0],9:F3}");
}
