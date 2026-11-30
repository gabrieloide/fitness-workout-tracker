using System.Diagnostics;
using System.Text.Json;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Workout_Tracker;
using Workout_Tracker.DTO.Workout;

// Uso:  dotnet run -c Release --project Bench
// Lee la cadena de conexion del appsettings.json de la API (no la copia a ningun sitio).
// Mide la consulta analitica de historial por ejercicio dentro del proceso, sin HTTP ni JSON.

const string BenchEmail = "bench_user@test.local";
const int ExerciseId = 1;
const int Rounds = 8;            // cada variante se mide en 8 rondas alternadas
const int ItersPerRound = 100;   // 100 consultas por ronda (devuelve 2000 filas cada una)
const int Warmup = 50;

var appsettings = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Workout Tracker", "appsettings.json"));
using var doc = JsonDocument.Parse(File.ReadAllText(appsettings));
var connectionString = doc.RootElement.GetProperty("ConnectionStrings").GetProperty("DefaultConnection").GetString()!;

var options = new DbContextOptionsBuilder<WorkoutTrackerDb>()
    .UseNpgsql(connectionString)
    .Options;

await using var dataSource = NpgsqlDataSource.Create(connectionString);

int userId;
await using (var db = new WorkoutTrackerDb(options))
{
    userId = await db.Users.Where(u => u.Email == BenchEmail).Select(u => u.Id).FirstAsync();
}
Console.WriteLine($"Usuario de benchmark: id {userId}, exerciseId {ExerciseId}\n");

const string DapperSql = """
    SELECT w."Id" AS "WorkoutId",
           w."DateStart" AS "DateStart",
           COUNT(*)::int AS "TotalSets",
           MAX(ws."WeightKg") AS "MaxWeightKg",
           SUM(ws."WeightKg" * ws."Reps") AS "TotalVolume"
    FROM "Workouts" w
    INNER JOIN "WorkoutSets" ws ON ws."WorkoutId" = w."Id"
    WHERE w."userId" = @UserId AND ws."ExerciseId" = @ExerciseId
    GROUP BY w."Id", w."DateStart"
    ORDER BY w."DateStart" DESC
    """;

var variants = new List<(string Name, Func<Task<int>> Run)>
{
    ("EF Core LINQ", async () =>
    {
        await using var db = new WorkoutTrackerDb(options);
        var list = await db.WorkoutSets
            .AsNoTracking()
            .Where(ws => ws.ExerciseId == ExerciseId && ws.Workout.userId == userId)
            .GroupBy(ws => new { ws.WorkoutId, ws.Workout.DateStart })
            .OrderByDescending(g => g.Key.DateStart)
            .Select(g => new ExerciseHistoryDTO(
                g.Key.WorkoutId,
                g.Key.DateStart,
                g.Count(),
                g.Max(x => x.WeightKg),
                g.Sum(x => x.WeightKg * x.Reps)))
            .ToListAsync();
        return list.Count;
    }),

    ("Dapper", async () =>
    {
        await using var conn = await dataSource.OpenConnectionAsync();
        var list = (await conn.QueryAsync<ExerciseHistoryDTO>(DapperSql, new { ExerciseId, UserId = userId })).AsList();
        return list.Count;
    }),
};

// Comprobacion: ambas deben devolver lo mismo.
foreach (var (name, run) in variants)
{
    Console.WriteLine($"  {name}: {await run()} filas");
}
Console.WriteLine();

// Calentamiento: JIT, cache de EF Core, pool de conexiones.
foreach (var (_, run) in variants)
    for (int i = 0; i < Warmup; i++) await run();

// Rondas alternadas (A, B, A, B...)
var samples = variants.ToDictionary(v => v.Name, _ => new List<double>());
for (int r = 0; r < Rounds; r++)
{
    foreach (var (name, run) in variants)
    {
        for (int i = 0; i < ItersPerRound; i++)
        {
            var t0 = Stopwatch.GetTimestamp();
            await run();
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
