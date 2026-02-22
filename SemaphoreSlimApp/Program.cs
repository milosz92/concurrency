using System.Diagnostics;

Console.WriteLine("=== SEMAPHORESLIM DEMO ===");
Console.WriteLine("SemaphoreSlim: Lightweight, single-process, async-friendly\n");
Console.WriteLine("Use cases: Limiting concurrent async operations, resource pools, rate limiting\n");

while (true)
{
    Console.WriteLine("\nScenarios:");
    Console.WriteLine("1 - Basic: Limit concurrent access (3 slots, 6 tasks)");
    Console.WriteLine("2 - Database connection pool (simulate real DB connections)");
    Console.WriteLine("3 - Rate limiting API calls");
    Console.WriteLine("4 - WaitAsync with timeout");
    Console.WriteLine("exit - Exit");
    Console.Write("\n> ");
    
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input)) continue;
    
    switch (input)
    {
        case "1":
            await BasicDemo();
            break;
        case "2":
            await DatabasePoolDemo();
            break;
        case "3":
            await RateLimitingDemo();
            break;
        case "4":
            await TimeoutDemo();
            break;
        case "exit":
            return;
        default:
            Console.WriteLine("Unknown command!");
            break;
    }
}

async Task BasicDemo()
{
    Console.WriteLine("\n--- Basic Scenario: 3 slots, 6 tasks ---");
    Console.WriteLine("Only 3 tasks can run at the same time\n");
    
    // Create semaphore with 3 available slots
    var semaphore = new SemaphoreSlim(3, 3);
    var tasks = new List<Task>();
    
    for (int i = 1; i <= 6; i++)
    {
        int taskId = i;
        tasks.Add(Task.Run(async () =>
        {
            Console.WriteLine($"Task {taskId}: Waiting... (Available: {semaphore.CurrentCount}/3)");
            
            await semaphore.WaitAsync(); // Wait for a slot
            try
            {
                Console.WriteLine($"  ✓ Task {taskId}: Got a slot! Working...");
                await Task.Delay(1500); // Do some work
                Console.WriteLine($"  ✓ Task {taskId}: Done");
            }
            finally
            {
                semaphore.Release(); // Always release!
            }
        }));
    }
    
    await Task.WhenAll(tasks);
    Console.WriteLine("\n✓ All tasks completed!");
}

async Task DatabasePoolDemo()
{
    //Console.WriteLine("\n--- Database Connection Pool ---");
    //Console.WriteLine("You have 2 database connections, 5 operations need them\n");
    
    //var connectionPool = new SemaphoreSlim(2, 2); // Only 2 connections available
    
    //var operations = new List<Task>();
    //for (int i = 1; i <= 5; i++)
    //{
    //    int opId = i;
    //    operations.Add(Task.Run(async () =>
    //    {
    //        Console.WriteLine($"[Query {opId}] Waiting for database connection...");
            
    //        await connectionPool.WaitAsync();
    //        try
    //        {
    //            Console.WriteLine($"  🔗 [Query {opId}] Connected! Executing query...");
    //            await Task.Delay(2000); // Simulate query execution
    //            Console.WriteLine($"  ✓ [Query {opId}] Query completed");
    //        }
    //        finally
    //        {
    //            connectionPool.Release();
    //            Console.WriteLine($"    [Query {opId}] Connection returned to pool");
    //        }
    //    }));
    //}
    
    //await Task.WhenAll(operations);
    //Console.WriteLine("\n✓ All queries completed!");
    //Console.WriteLine($"Final pool state: {connectionPool.CurrentCount}/2 connections available");
}

async Task RateLimitingDemo()
{
    Console.WriteLine("\n--- Rate Limiting API Calls ---");
    Console.WriteLine("Making 8 API calls, but only 2 can run at the same time\n");
    
    var rateLimiter = new SemaphoreSlim(2, 2); // Max 2 concurrent calls
    var stopwatch = Stopwatch.StartNew();
    
    var tasks = Enumerable.Range(1, 8).Select(async callId =>
    {
        await rateLimiter.WaitAsync();44

        try
        {
            var start = stopwatch.Elapsed.TotalSeconds;
            Console.WriteLine($"[{start:F1}s] 🌐 API Call {callId} - Started");
            
            await Task.Delay(1000); // Simulate API call
            
            var end = stopwatch.Elapsed.TotalSeconds;
            Console.WriteLine($"[{end:F1}s] ✓ API Call {callId} - Completed");
        }
        finally
        {
            rateLimiter.Release();
        }
    });
    
    await Task.WhenAll(tasks);
    Console.WriteLine($"\n✓ All calls completed in {stopwatch.Elapsed.TotalSeconds:F1}s");
    Console.WriteLine("Notice: Calls ran in pairs (max 2 concurrent)");
}

async Task TimeoutDemo()
{
    Console.WriteLine("\n--- Timeout with WaitAsync ---");
    Console.WriteLine("What happens when you can't get access in time?\n");
    
    var semaphore = new SemaphoreSlim(1, 1); // Only 1 slot
    
    // Task 1: Takes the slot and holds it
    var holder = Task.Run(async () =>
    {
        await semaphore.WaitAsync();
        Console.WriteLine("Task 1: I got the slot! Holding it for 3 seconds...");
        await Task.Delay(3000);
        Console.WriteLine("Task 1: Releasing now");
        semaphore.Release();
    });
    
    await Task.Delay(100); // Make sure Task 1 gets it first
    
    // Task 2: Tries with short timeout (will fail)
    var shortTimeout = Task.Run(async () =>
    {
        Console.WriteLine("Task 2: Trying to get slot (1 second timeout)...");
        bool gotIt = await semaphore.WaitAsync(TimeSpan.FromSeconds(1));
        
        if (gotIt)
        {
            Console.WriteLine("Task 2: Got it!");
            semaphore.Release();
        }
        else
        {
            Console.WriteLine("Task 2: ✗ TIMEOUT! Couldn't get the slot");
        }
    });
    
    // Task 3: Tries with longer timeout (will succeed)
    var longTimeout = Task.Run(async () =>
    {
        await Task.Delay(200); // Start a bit later
        Console.WriteLine("Task 3: Trying to get slot (5 second timeout)...");
        bool gotIt = await semaphore.WaitAsync(TimeSpan.FromSeconds(5));
        
        if (gotIt)
        {
            Console.WriteLine("Task 3: ✓ Got it!");
            semaphore.Release();
        }
        else
        {
            Console.WriteLine("Task 3: ✗ TIMEOUT! Couldn't get the slot");
        }
    });
    
    await Task.WhenAll(holder, shortTimeout, longTimeout);
    Console.WriteLine("\n✓ Demo completed!");
    Console.WriteLine("Task 2 timed out, but Task 3 waited long enough and succeeded");
}
