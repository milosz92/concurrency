using System.Diagnostics;

// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");

Console.WriteLine("=== SEMAPHORE DEMO ===");
Console.WriteLine("Semaphore: Heavier, can work across processes (named semaphores)\n");
Console.WriteLine("Use cases: Cross-process coordination, legacy code, non-async scenarios\n");

while (true)
{
    Console.WriteLine("\nScenarios:");
    Console.WriteLine("1 - Basic: Limit concurrent threads (3 slots, 6 threads)");
    Console.WriteLine("2 - Named Semaphore (cross-process) - RUN MULTIPLE INSTANCES!");
    Console.WriteLine("3 - Compare: Semaphore vs SemaphoreSlim");
    Console.WriteLine("exit - Exit");
    Console.Write("\n> ");
    
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input)) continue;
    
    switch (input)
    {
        case "1":
            BasicDemo();
            break;
        case "2":
            NamedSemaphoreDemo();
            break;
        case "3":
            ComparisonDemo();
            break;
        case "exit":
            return;
        default:
            Console.WriteLine("Unknown command!");
            break;
    }
}

void BasicDemo()
{
    Console.WriteLine("\n--- Basic Scenario: 3 slots, 6 threads ---");
    Console.WriteLine("Only 3 threads can run at the same time\n");
    
    using var semaphore = new Semaphore(3, 3); // 3 slots available
    var threads = new List<Thread>();
    
    for (int i = 1; i <= 6; i++)
    {
        int threadId = i;
        var thread = new Thread(() =>
        {
            Console.WriteLine($"Thread {threadId}: Waiting for a slot...");
            
            semaphore.WaitOne(); // Wait for a slot (blocks the thread)
            try
            {
                Console.WriteLine($"  ✓ Thread {threadId}: Got a slot! Working...");
                Thread.Sleep(1500); // Do some work
                Console.WriteLine($"  ✓ Thread {threadId}: Done");
            }
            finally
            {
                semaphore.Release(); // Always release!
            }
        });
        
        threads.Add(thread);
        thread.Start();
    }
    
    // Wait for all threads to complete
    foreach (var thread in threads)
    {
        thread.Join();
    }
    
    Console.WriteLine("\n✓ All threads completed!");
}

void NamedSemaphoreDemo()
{
    Console.WriteLine("\n--- Named Semaphore (Cross-Process) ---");
    Console.WriteLine("This is the KEY DIFFERENCE: Named semaphores work across processes!\n");
    
    string semaphoreName = "Global\\MySemaphoreDemo";
    
    try
    {
        // Create or open a named semaphore (2 slots)
        using var namedSemaphore = new Semaphore(2, 2, semaphoreName, out bool createdNew);
        
        if (createdNew)
        {
            Console.WriteLine($"✓ CREATED new semaphore: '{semaphoreName}'");
        }
        else
        {
            Console.WriteLine($"✓ OPENED existing semaphore: '{semaphoreName}'");
            Console.WriteLine("  (Another instance of this app is already running!)");
        }
        
        Console.WriteLine("\n💡 TIP: Open another Command Prompt and run this app again!");
        Console.WriteLine("💡 Both instances will share the same 2 slots!\n");
        
        var threads = new List<Thread>();
        for (int i = 1; i <= 4; i++)
        {
            int threadId = i;
            var thread = new Thread(() =>
            {
                Console.WriteLine($"[Thread {threadId}] Trying to acquire slot...");
                
                namedSemaphore.WaitOne();
                try
                {
                    Console.WriteLine($"  ✓ [Thread {threadId}] Got slot! Working for 3 seconds...");
                    Console.WriteLine($"    (If another app instance is running, it's also limited by these 2 slots!)");
                    Thread.Sleep(3000);
                }
                finally
                {
                    Console.WriteLine($"  ✓ [Thread {threadId}] Releasing slot");
                    namedSemaphore.Release();
                }
            });
            
            threads.Add(thread);
            thread.Start();
        }
        
        foreach (var thread in threads)
        {
            thread.Join();
        }
        
        Console.WriteLine("\n✓ All threads completed!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"✗ Error: {ex.Message}");
        Console.WriteLine("Note: Named semaphores may require specific OS permissions");
    }
}

void ComparisonDemo()
{
    Console.WriteLine("\n=== Semaphore vs SemaphoreSlim ===\n");
    
    Console.WriteLine("WHEN TO USE SEMAPHORE:");
    Console.WriteLine("  ✓ Need cross-process synchronization (Named Semaphore)");
    Console.WriteLine("  ✓ Working with legacy/non-async code");
    Console.WriteLine("  ✓ Need to work with WaitHandle");
    Console.WriteLine();
    
    Console.WriteLine("WHEN TO USE SEMAPHORESLIM:");
    Console.WriteLine("  ✓ Modern async/await code (WaitAsync)");
    Console.WriteLine("  ✓ Single process only");
    Console.WriteLine("  ✓ Want better performance");
    Console.WriteLine("  ✓ Want to monitor CurrentCount");
    Console.WriteLine();
    
    Console.WriteLine("KEY DIFFERENCE:");
    Console.WriteLine("  • Semaphore = Can be NAMED → works across multiple processes");
    Console.WriteLine("  • SemaphoreSlim = Lighter & faster but SINGLE PROCESS ONLY");
    Console.WriteLine();
    
    Console.WriteLine("EXAMPLE:");
    Console.WriteLine("  Semaphore: Multiple apps need to limit shared resource (e.g., 2 printer instances)");
    Console.WriteLine("  SemaphoreSlim: Within one app, limit concurrent async API calls");
    Console.WriteLine();
    
    Console.WriteLine("RECOMMENDATION:");
    Console.WriteLine("  → Use SemaphoreSlim for most modern C# code");
    Console.WriteLine("  → Use Semaphore ONLY when you need cross-process coordination");
}
