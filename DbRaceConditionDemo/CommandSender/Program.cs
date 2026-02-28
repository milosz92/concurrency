using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Dapper;

Console.WriteLine("=== COMMAND SENDER ===");
Console.WriteLine("This app will send 500 commands to increment salary\n");

var connectionString = "Server=localhost,1433;Database=RaceConditionDemo;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;";

await EnsureDatabaseExistsAsync(connectionString);
await InitializeDatabaseAsync(connectionString);

Console.WriteLine("Database initialized successfully!");
Console.WriteLine("Waiting 3 seconds for workers to start...\n");
await Task.Delay(3000);

await SendCommandsAsync(connectionString);

Console.WriteLine("\n=== SUMMARY ===");
Console.WriteLine("Commands sent: 500");
Console.WriteLine("Each command value: +1, +2, +3, ..., +500");
Console.WriteLine($"Expected final salary: {CalculateExpectedTotal()}");
Console.WriteLine("\nCommands are in the queue.");
Console.WriteLine("Workers should now be processing them simultaneously!");
Console.WriteLine("\nPress any key to exit...");
Console.ReadKey();

async Task EnsureDatabaseExistsAsync(string connStr)
{
    var builder = new SqlConnectionStringBuilder(connStr);
    var dbName = builder.InitialCatalog;
    builder.InitialCatalog = "master";

    using var connection = new SqlConnection(builder.ConnectionString);
    await connection.OpenAsync();

    var exists = await connection.ExecuteScalarAsync<int>(
        "SELECT COUNT(*) FROM sys.databases WHERE name = @dbName",
        new { dbName });

    if (exists == 0)
    {
        Console.WriteLine($"Creating database '{dbName}'...");
        await connection.ExecuteAsync($"CREATE DATABASE [{dbName}]");
    }
}

async Task InitializeDatabaseAsync(string connStr)
{
    using var connection = new SqlConnection(connStr);
    await connection.OpenAsync();

    await connection.ExecuteAsync(@"
        IF OBJECT_ID('Commands', 'U') IS NOT NULL DROP TABLE Commands;
        IF OBJECT_ID('Salary', 'U') IS NOT NULL DROP TABLE Salary;

        CREATE TABLE Commands (
            Id INT IDENTITY(1,1) PRIMARY KEY,
            IncrementValue INT NOT NULL,
            CreatedAt DATETIME2 DEFAULT GETDATE()
        );

        CREATE TABLE Salary (
            Id INT PRIMARY KEY DEFAULT 1,
            CurrentValue INT NOT NULL DEFAULT 0,
            LastUpdated DATETIME2 DEFAULT GETDATE(),
            CONSTRAINT CHK_SingleRow CHECK (Id = 1)
        );

        INSERT INTO Salary (Id, CurrentValue) VALUES (1, 0);
    ");
}

async Task SendCommandsAsync(string connStr)
{
    using var connection = new SqlConnection(connStr);
    await connection.OpenAsync();

    Console.WriteLine("Sending 500 commands...\n");

    for (int i = 1; i <= 500; i++)
    {
        await connection.ExecuteAsync(
            "INSERT INTO Commands (IncrementValue) VALUES (@value)",
            new { value = i });

        if (i % 100 == 0)
        {
            Console.WriteLine($"Sent {i} commands...");
        }
    }

    Console.WriteLine("\nAll 500 commands sent!");
}

int CalculateExpectedTotal()
{
    return Enumerable.Range(1, 500).Sum();
}
