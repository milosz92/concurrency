using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Dapper;

var workerId = args.Length > 0 ? args[0] : Guid.NewGuid().ToString()[..8];
var random = new Random();

Console.WriteLine($"=== WORKER {workerId} ===");
Console.WriteLine("Processing commands and updating salary\n");

var connectionString = "Server=localhost,1433;Database=RaceConditionDemo;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;";

Console.WriteLine("Waiting for commands to be ready...");
await WaitForCommandsAsync(connectionString);

Console.WriteLine($"[Worker {workerId}] Commands detected! Starting in 2 seconds...");
await Task.Delay(2000);

var startupDelay = random.Next(0, 500);
await Task.Delay(startupDelay);

Console.WriteLine($"[Worker {workerId}] STARTING NOW!\n");
await ProcessCommandsAsync(connectionString, workerId);

Console.WriteLine("\n=== FINAL RESULT ===");
await ShowFinalResultAsync(connectionString, workerId);

Console.WriteLine("\nPress any key to exit...");
Console.ReadKey();

async Task WaitForCommandsAsync(string connStr)
{
    while (true)
    {
        using var connection = new SqlConnection(connStr);
        await connection.OpenAsync();
        
        var count = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Commands");
        if (count > 0)
        {
            break;
        }
        
        await Task.Delay(500);
    }
}

async Task ProcessCommandsAsync(string connStr, string wId)
{
    while (true)
    {
        using var connection = new SqlConnection(connStr);
        await connection.OpenAsync();

        // Set READ UNCOMMITTED isolation level to allow dirty reads
        await connection.ExecuteAsync("SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED");

        var command = await connection.QueryFirstOrDefaultAsync<Command>(
            "SELECT TOP 1 Id, IncrementValue FROM Commands ORDER BY Id");

        if (command == null)
        {
            Console.WriteLine($"[Worker {wId}] No more commands. Done!");
            break;
        }

        await ProcessCommandWithRaceCondition(connection, command, wId);
        
        // Random delay between commands to create more race condition opportunities
        var delay = random.Next(1, 10);
        await Task.Delay(delay);
    }
}

async Task ProcessCommandWithRaceCondition(SqlConnection connection, Command command, string wId)
{
    Console.WriteLine($"[Worker {wId}] Processing command {command.Id}: +{command.IncrementValue}");

    // Random delay before reading to create different timings
    await Task.Delay(random.Next(0, 20));

    // Step 1: Read current salary WITH NOLOCK to allow concurrent reads
    var currentSalary = await connection.ExecuteScalarAsync<int>(
        "SELECT CurrentValue FROM Salary WITH (NOLOCK) WHERE Id = 1");

    Console.WriteLine($"[Worker {wId}]   Read salary: {currentSalary}");

    // Step 2: Random processing time - creates overlapping windows
    var processingTime = random.Next(50, 200);
    await Task.Delay(processingTime);

    // Step 3: Calculate new value
    var newSalary = currentSalary + command.IncrementValue;
    Console.WriteLine($"[Worker {wId}]   Calculated: {newSalary}");

    // Random delay before writing
    await Task.Delay(random.Next(0, 30));

    // Step 4: Write the new value (THIS WILL OVERWRITE OTHER WORKERS' UPDATES!)
    await connection.ExecuteAsync(
        "UPDATE Salary SET CurrentValue = @newValue, LastUpdated = GETDATE() WHERE Id = 1",
        new { newValue = newSalary });

    Console.WriteLine($"[Worker {wId}]   Wrote: {newSalary}");

    // Step 5: Delete the processed command
    await connection.ExecuteAsync(
        "DELETE FROM Commands WHERE Id = @id",
        new { id = command.Id });

    Console.WriteLine($"[Worker {wId}]   Deleted command {command.Id}\n");
}

async Task ShowFinalResultAsync(string connStr, string wId)
{
    using var connection = new SqlConnection(connStr);
    await connection.OpenAsync();

    var finalSalary = await connection.ExecuteScalarAsync<int>(
        "SELECT CurrentValue FROM Salary WHERE Id = 1");

    var remainingCommands = await connection.ExecuteScalarAsync<int>(
        "SELECT COUNT(*) FROM Commands");

    Console.WriteLine($"[Worker {wId}] Final salary: {finalSalary}");
    Console.WriteLine($"[Worker {wId}] Expected: 125250 (sum of 1..500)");
    Console.WriteLine($"[Worker {wId}] Difference: {finalSalary - 125250}");
    Console.WriteLine($"[Worker {wId}] Remaining commands: {remainingCommands}");

    if (finalSalary != 125250)
    {
        var lost = 125250 - finalSalary;
        Console.WriteLine($"\nRACE CONDITION DETECTED!");
        Console.WriteLine($"Lost updates worth: {lost}");
    }
    else
    {
        Console.WriteLine($"\nCorrect result (or got lucky!)");
    }
}

record Command(int Id, int IncrementValue);
