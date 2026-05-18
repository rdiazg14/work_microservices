using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Voting")
    ?? "Host=db;Port=5432;Username=postgres;Password=postgres;Database=voting";

app.MapGet("/", async () =>
{
    var results = await ReadResults(connectionString);
    var total = results.Cats + results.Dogs;
    var catsPercent = total == 0 ? 50 : Math.Round(results.Cats * 100.0 / total, 1);
    var dogsPercent = total == 0 ? 50 : Math.Round(results.Dogs * 100.0 / total, 1);

    return Results.Content($$"""
        <!doctype html>
        <html lang="en">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <meta http-equiv="refresh" content="3">
          <title>Cats vs Dogs - Results</title>
          <style>
            * { box-sizing: border-box; }
            body {
              margin: 0;
              min-height: 100vh;
              font-family: Arial, Helvetica, sans-serif;
              color: #17202a;
              background: linear-gradient(90deg, #2196f3 {{catsPercent}}%, #00b8b5 {{catsPercent}}%);
              display: grid;
              place-items: center;
            }
            main {
              width: min(720px, calc(100vw - 32px));
              background: white;
              padding: 32px;
              border-radius: 8px;
              box-shadow: 0 18px 50px rgba(0,0,0,.18);
            }
            h1 { margin: 0 0 24px; font-size: 32px; }
            .grid { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; }
            .choice { padding: 24px; border: 1px solid #d8e0e6; border-radius: 8px; }
            .label { font-size: 18px; text-transform: uppercase; font-weight: 700; }
            .value { font-size: 48px; font-weight: 700; margin-top: 12px; }
            .cats { color: #2196f3; }
            .dogs { color: #00a8a6; }
            .total { margin-top: 24px; color: #53616c; }
            @media (max-width: 560px) { .grid { grid-template-columns: 1fr; } }
          </style>
        </head>
        <body>
          <main>
            <h1>Cats vs Dogs</h1>
            <section class="grid">
              <div class="choice cats">
                <div class="label">Cats</div>
                <div class="value">{{catsPercent}}%</div>
                <div>{{results.Cats}} votes</div>
              </div>
              <div class="choice dogs">
                <div class="label">Dogs</div>
                <div class="value">{{dogsPercent}}%</div>
                <div>{{results.Dogs}} votes</div>
              </div>
            </section>
            <div class="total">Total votes: {{total}}. Refreshes every 3 seconds.</div>
          </main>
        </body>
        </html>
        """, "text/html");
});

app.Run();

static async Task<(int Cats, int Dogs)> ReadResults(string connectionString)
{
    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    await using (var setup = connection.CreateCommand())
    {
        setup.CommandText = @"CREATE TABLE IF NOT EXISTS votes (
                                id VARCHAR(255) PRIMARY KEY,
                                vote VARCHAR(255) NOT NULL
                              )";
        await setup.ExecuteNonQueryAsync();
    }

    await using var command = connection.CreateCommand();
    command.CommandText = "SELECT vote, COUNT(*) FROM votes GROUP BY vote";

    var cats = 0;
    var dogs = 0;
    await using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        var vote = reader.GetString(0);
        var count = Convert.ToInt32(reader.GetInt64(1));
        if (vote == "a")
        {
            cats = count;
        }
        else if (vote == "b")
        {
            dogs = count;
        }
    }

    return (cats, dogs);
}
