using System.Net;
using System.Text;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Voting")
    ?? "Host=db;Port=5432;Username=postgres;Password=postgres;Database=voting";

app.MapGet("/", async (HttpRequest request) =>
{
    var query = request.Query["q"].ToString();
    if (string.IsNullOrWhiteSpace(query))
    {
        query = "SELECT id, vote FROM votes ORDER BY id DESC LIMIT 12";
    }

    var snapshot = await ReadSnapshot(connectionString, query);
    var total = snapshot.Cats + snapshot.Dogs;
    var catsPercent = total == 0 ? 50 : Math.Round(snapshot.Cats * 100.0 / total, 1);
    var dogsPercent = total == 0 ? 50 : Math.Round(snapshot.Dogs * 100.0 / total, 1);
    var queryForForm = Html(query);
    var queryForRefresh = WebUtility.UrlEncode(query);
    var recentRows = BuildRows(snapshot.RecentVotes);
    var queryRows = BuildRows(snapshot.QueryRows);
    var queryHeaders = BuildHeaders(snapshot.QueryHeaders);
    var queryError = string.IsNullOrWhiteSpace(snapshot.QueryError)
        ? ""
        : $"""<div class="error">{Html(snapshot.QueryError)}</div>""";

    return Results.Content($$"""
        <!doctype html>
        <html lang="en">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <meta http-equiv="refresh" content="3; url=/?q={{queryForRefresh}}">
          <title>Cats vs Dogs - PostgreSQL Evidence</title>
          <style>
            * { box-sizing: border-box; }
            body {
              margin: 0;
              min-height: 100vh;
              font-family: Arial, Helvetica, sans-serif;
              color: #17202a;
              background: #eef3f6;
            }
            main {
              min-height: 100vh;
              display: grid;
              grid-template-columns: 1fr 1fr;
            }
            section {
              padding: 28px;
            }
            .results {
              color: #fff;
              background: linear-gradient(90deg, #2196f3 {{catsPercent}}%, #00a8a6 {{catsPercent}}%);
              display: flex;
              align-items: center;
              justify-content: center;
            }
            .results-box {
              width: min(520px, 100%);
              background: rgba(255, 255, 255, .95);
              color: #17202a;
              padding: 28px;
              border-radius: 8px;
              box-shadow: 0 18px 50px rgba(0,0,0,.16);
            }
            h1, h2 { margin: 0; }
            h1 { font-size: 34px; margin-bottom: 24px; }
            h2 { font-size: 20px; margin-bottom: 16px; }
            .grid {
              display: grid;
              grid-template-columns: 1fr 1fr;
              gap: 16px;
            }
            .choice {
              padding: 22px;
              border: 1px solid #d8e0e6;
              border-radius: 8px;
              background: #fff;
            }
            .label {
              font-size: 16px;
              text-transform: uppercase;
              font-weight: 700;
            }
            .value {
              font-size: 48px;
              font-weight: 700;
              margin-top: 12px;
            }
            .cats { color: #2196f3; }
            .dogs { color: #00a8a6; }
            .total {
              margin-top: 24px;
              color: #53616c;
            }
            .database {
              background: #101820;
              color: #d7e1e8;
              overflow: auto;
            }
            .db-shell {
              max-width: 780px;
              margin: 0 auto;
            }
            .status {
              display: flex;
              gap: 10px;
              flex-wrap: wrap;
              margin: 16px 0 20px;
              color: #9fb1bd;
              font-size: 14px;
            }
            .pill {
              border: 1px solid #304655;
              border-radius: 999px;
              padding: 6px 10px;
            }
            table {
              width: 100%;
              border-collapse: collapse;
              background: #0b1218;
              font-size: 14px;
              margin-bottom: 22px;
            }
            th, td {
              padding: 10px 12px;
              border-bottom: 1px solid #223340;
              text-align: left;
              white-space: nowrap;
            }
            th {
              color: #7dd3fc;
              background: #14212b;
              font-weight: 700;
            }
            td {
              font-family: Consolas, Monaco, monospace;
            }
            form {
              display: grid;
              gap: 10px;
              margin-bottom: 14px;
            }
            textarea {
              width: 100%;
              min-height: 86px;
              resize: vertical;
              border: 1px solid #304655;
              border-radius: 8px;
              background: #0b1218;
              color: #e5eef4;
              padding: 12px;
              font: 14px Consolas, Monaco, monospace;
            }
            button {
              justify-self: start;
              border: 0;
              border-radius: 8px;
              background: #7dd3fc;
              color: #071018;
              padding: 10px 14px;
              font-weight: 700;
              cursor: pointer;
            }
            .error {
              color: #fecaca;
              background: #451a1a;
              border: 1px solid #7f1d1d;
              border-radius: 8px;
              padding: 10px 12px;
              margin-bottom: 12px;
            }
            @media (max-width: 900px) {
              main { grid-template-columns: 1fr; }
              .results { min-height: 50vh; }
              .grid { grid-template-columns: 1fr; }
            }
          </style>
        </head>
        <body>
          <main>
            <section class="results">
              <div class="results-box">
                <h1>Cats vs Dogs</h1>
                <div class="grid">
                  <div class="choice cats">
                    <div class="label">Cats</div>
                    <div class="value">{{catsPercent}}%</div>
                    <div>{{snapshot.Cats}} votes</div>
                  </div>
                  <div class="choice dogs">
                    <div class="label">Dogs</div>
                    <div class="value">{{dogsPercent}}%</div>
                    <div>{{snapshot.Dogs}} votes</div>
                  </div>
                </div>
                <div class="total">Total votes: {{total}}. Auto refresh cada 3 segundos.</div>
              </div>
            </section>

            <section class="database">
              <div class="db-shell">
                <h2>PostgreSQL / voting / votes</h2>
                <div class="status">
                  <span class="pill">host: db</span>
                  <span class="pill">database: voting</span>
                  <span class="pill">rows: {{total}}</span>
                </div>

                <h2>Registros recientes</h2>
                <table>
                  <thead><tr><th>id</th><th>vote</th><th>label</th></tr></thead>
                  <tbody>{{recentRows}}</tbody>
                </table>

                <h2>Consulta SQL simple</h2>
                <form method="get">
                  <textarea name="q">{{queryForForm}}</textarea>
                  <button type="submit">Ejecutar SELECT</button>
                </form>
                {{queryError}}
                <table>
                  <thead><tr>{{queryHeaders}}</tr></thead>
                  <tbody>{{queryRows}}</tbody>
                </table>
              </div>
            </section>
          </main>
        </body>
        </html>
        """, "text/html");
});

app.Run();

static async Task<DbSnapshot> ReadSnapshot(string connectionString, string query)
{
    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    await EnsureSchema(connection);

    var totals = await ReadTotals(connection);
    var recentVotes = await ReadTable(connection, "SELECT id, vote, CASE vote WHEN 'a' THEN 'Cats' WHEN 'b' THEN 'Dogs' ELSE vote END AS label FROM votes ORDER BY id DESC LIMIT 12");
    var queryResult = await RunSelect(connection, query);

    return new DbSnapshot(
        totals.Cats,
        totals.Dogs,
        recentVotes.Headers,
        recentVotes.Rows,
        queryResult.Headers,
        queryResult.Rows,
        queryResult.Error);
}

static async Task EnsureSchema(NpgsqlConnection connection)
{
    await using var setup = connection.CreateCommand();
    setup.CommandText = @"CREATE TABLE IF NOT EXISTS votes (
                            id VARCHAR(255) PRIMARY KEY,
                            vote VARCHAR(255) NOT NULL
                          )";
    await setup.ExecuteNonQueryAsync();
}

static async Task<(int Cats, int Dogs)> ReadTotals(NpgsqlConnection connection)
{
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

static async Task<QueryResult> RunSelect(NpgsqlConnection connection, string query)
{
    var trimmed = query.Trim();
    if (!trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
    {
        return new QueryResult(new[] { "message" }, new[] { new[] { "Solo se permiten consultas SELECT para la demo." } }, "");
    }

    try
    {
        return await ReadTable(connection, trimmed);
    }
    catch (Exception ex)
    {
        return new QueryResult(new[] { "error" }, Array.Empty<string[]>(), ex.Message);
    }
}

static async Task<QueryResult> ReadTable(NpgsqlConnection connection, string sql)
{
    await using var command = connection.CreateCommand();
    command.CommandText = sql;

    await using var reader = await command.ExecuteReaderAsync();
    var headers = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
    var rows = new List<string[]>();

    while (await reader.ReadAsync())
    {
        var values = new string[reader.FieldCount];
        for (var i = 0; i < reader.FieldCount; i++)
        {
            values[i] = reader.IsDBNull(i) ? "NULL" : Convert.ToString(reader.GetValue(i)) ?? "";
        }

        rows.Add(values);
    }

    return new QueryResult(headers, rows, "");
}

static string BuildHeaders(IReadOnlyList<string> headers)
{
    if (headers.Count == 0)
    {
        return "<th>sin resultados</th>";
    }

    return string.Join("", headers.Select(header => $"<th>{Html(header)}</th>"));
}

static string BuildRows(IReadOnlyList<string[]> rows)
{
    if (rows.Count == 0)
    {
        return """<tr><td colspan="99">Sin registros todavia</td></tr>""";
    }

    var builder = new StringBuilder();
    foreach (var row in rows)
    {
        builder.Append("<tr>");
        foreach (var cell in row)
        {
            builder.Append("<td>").Append(Html(cell)).Append("</td>");
        }
        builder.Append("</tr>");
    }

    return builder.ToString();
}

static string Html(string value) => WebUtility.HtmlEncode(value);

record QueryResult(string[] Headers, IReadOnlyList<string[]> Rows, string Error);

record DbSnapshot(
    int Cats,
    int Dogs,
    string[] RecentHeaders,
    IReadOnlyList<string[]> RecentVotes,
    string[] QueryHeaders,
    IReadOnlyList<string[]> QueryRows,
    string QueryError);
