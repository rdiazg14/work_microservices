using System;
using System.Data.Common;
using System.Threading;
using Npgsql;

namespace Worker
{
    public class Program
    {
        private static readonly string[] Choices = { "a", "b" };

        public static int Main(string[] args)
        {
            try
            {
                var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Voting")
                    ?? "Host=db;Port=5432;Username=postgres;Password=postgres;Database=voting";

                using var pgsql = OpenDbConnection(connectionString);
                var random = new Random();
                var counter = 1;

                while (true)
                {
                    var voterId = $"demo-voter-{counter:000000}";
                    var vote = Choices[random.Next(Choices.Length)];

                    UpdateVote(pgsql, voterId, vote);
                    Console.WriteLine($"Demo vote saved: voter={voterId}, vote={(vote == "a" ? "Cats" : "Dogs")}");

                    counter++;
                    Thread.Sleep(3000);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.ToString());
                return 1;
            }
        }

        private static NpgsqlConnection OpenDbConnection(string connectionString)
        {
            while (true)
            {
                try
                {
                    var connection = new NpgsqlConnection(connectionString);
                    connection.Open();
                    EnsureSchema(connection);
                    Console.Error.WriteLine("Connected to db");
                    return connection;
                }
                catch (DbException)
                {
                    Console.Error.WriteLine("Waiting for db");
                    Thread.Sleep(1000);
                }
            }
        }

        private static void EnsureSchema(NpgsqlConnection connection)
        {
            using var command = connection.CreateCommand();
            command.CommandText = @"CREATE TABLE IF NOT EXISTS votes (
                                        id VARCHAR(255) PRIMARY KEY,
                                        vote VARCHAR(255) NOT NULL
                                    )";
            command.ExecuteNonQuery();
        }

        private static void UpdateVote(NpgsqlConnection connection, string voterId, string vote)
        {
            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO votes (id, vote)
                                    VALUES (@id, @vote)
                                    ON CONFLICT (id)
                                    DO UPDATE SET vote = EXCLUDED.vote";
            command.Parameters.AddWithValue("@id", voterId);
            command.Parameters.AddWithValue("@vote", vote);
            command.ExecuteNonQuery();
        }
    }
}
