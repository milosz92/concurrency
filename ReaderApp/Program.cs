using SharedLib;

Console.WriteLine("=== CONCURRENCY DEMO ===");
Console.WriteLine("Demonstrating ConcurrentDictionary race conditions and patterns\n");

while (true)
{
    Console.WriteLine("\nCommands:");
    Console.WriteLine("1 - Two tasks try to TryAdd SAME key (one wins, one loses)");
    Console.WriteLine("2 - Two tasks try to add SAME key to UnsafeDictionary (RACE!)");
    Console.WriteLine("3 - Two tasks use GetOrAdd for SAME key (only one creates value)");
    Console.WriteLine("4 - Two tasks use AddOrUpdate for SAME key (both update sequentially)");
    Console.WriteLine("5 - Demonstrate TryUpdate with concurrent modifications");
    Console.WriteLine("show     - Show all data");
    Console.WriteLine("clear    - Clear all data");
    Console.WriteLine("exit     - Exit");
    Console.Write("\n> ");
    
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input)) continue;
    
    var parts = input.Split(' ', 2);
    var command = parts[0];
    
    switch (command)
    {
        case "1":
            await RaceTryAdd();
            break;
        case "2":
            await RaceUnsafeDictionary();
            break;
        case "3":
            await DemoGetOrAdd();
            break;
        case "4":
            await DemoAddOrUpdate();
            break;
        case "5":
            await DemoTryUpdate();
            break;
        case "show":
            ShowAllData();
            break;
        case "clear":
            ClearAllData();
            break;
        case "exit":
            return;
        default:
            Console.WriteLine("Unknown command!");
            break;
    }
}

async Task RaceTryAdd()
{
    Console.WriteLine("\n--- Two tasks racing to TryAdd the SAME key ---");
    int key = 1000;
    string value = $"Data-{DateTime.Now:HH:mm:ss.fff}";
    
    var task1 = Task.Run(() =>
    {
        Thread.Sleep(1); // Small delay to increase race condition
        bool added = SharedDataStore.ConcurrentDictData.TryAdd(key, $"{value}-Task1");
        return new { TaskId = 1, Added = added };
    });
    
    var task2 = Task.Run(() =>
    {
        Thread.Sleep(1); // Small delay to increase race condition
        bool added = SharedDataStore.ConcurrentDictData.TryAdd(key, $"{value}-Task2");
        return new { TaskId = 2, Added = added };
    });
    
    var results = await Task.WhenAll(task1, task2);
    
    foreach (var result in results)
    {
        if (result.Added)
            Console.WriteLine($"? Task {result.TaskId} WON - Successfully added the value");
        else
            Console.WriteLine($"? Task {result.TaskId} LOST - Key was already added by other task");
    }
    
    if (SharedDataStore.ConcurrentDictData.TryGetValue(key, out var finalValue))
    {
        Console.WriteLine($"Final value at key [{key}]: {finalValue}");
    }
}

async Task RaceUnsafeDictionary()
{
    Console.WriteLine("\n--- Two tasks racing to add SAME key to UNSAFE Dictionary ---");
    int key = 2000;
    string value = $"Data-{DateTime.Now:HH:mm:ss.fff}";
    
    var task1 = Task.Run(() =>
    {
        try
        {
            bool exists = SharedDataStore.UnsafeDictionary.ContainsKey(key);
            Thread.Sleep(5); // Increase race condition window
            SharedDataStore.UnsafeDictionary[key] = $"{value}-Task1";
            return new { TaskId = 1, Success = true, AlreadyExisted = exists };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"? Task 1 CRASHED: {ex.GetType().Name}");
            return new { TaskId = 1, Success = false, AlreadyExisted = false };
        }
    });
    
    var task2 = Task.Run(() =>
    {
        try
        {
            bool exists = SharedDataStore.UnsafeDictionary.ContainsKey(key);
            Thread.Sleep(5); // Increase race condition window
            SharedDataStore.UnsafeDictionary[key] = $"{value}-Task2";
            return new { TaskId = 2, Success = true, AlreadyExisted = exists };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"? Task 2 CRASHED: {ex.GetType().Name}");
            return new { TaskId = 2, Success = false, AlreadyExisted = false };
        }
    });
    
    var results = await Task.WhenAll(task1, task2);
    
    foreach (var result in results)
    {
        if (result.Success)
        {
            if (result.AlreadyExisted)
                Console.WriteLine($"??  Task {result.TaskId} - Key existed, but wrote anyway (RACE!)");
            else
                Console.WriteLine($"? Task {result.TaskId} - Key didn't exist, added value");
        }
    }
    
    try
    {
        if (SharedDataStore.UnsafeDictionary.TryGetValue(key, out var finalValue))
        {
            Console.WriteLine($"Final value at key [{key}]: {finalValue}");
            Console.WriteLine("??  One task's write was lost!");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"? ERROR reading result: {ex.GetType().Name}");
    }
}

async Task DemoGetOrAdd()
{
    Console.WriteLine("\n--- Demonstrate GetOrAdd ---");
    Console.WriteLine("GetOrAdd will add the value if key doesn't exist, or return existing value");
    
    int key = 3000;
    
    var value1 = SharedDataStore.ConcurrentDictData.GetOrAdd(key, k => $"FirstValue-{DateTime.Now:HH:mm:ss.fff}");
    Console.WriteLine($"First call - GetOrAdd returned: {value1}");
    
    var value2 = SharedDataStore.ConcurrentDictData.GetOrAdd(key, k => $"SecondValue-{DateTime.Now:HH:mm:ss.fff}");
    Console.WriteLine($"Second call - GetOrAdd returned: {value2}");
    
    Console.WriteLine($"\n? Both calls returned the SAME value - factory only executed once!");
    
    await Task.CompletedTask;
}

async Task DemoAddOrUpdate()
{
    Console.WriteLine("\n--- Demonstrate AddOrUpdate ---");
    Console.WriteLine("AddOrUpdate will add if key doesn't exist, or update if it does");
    
    int key = 4000;
    
    var value1 = SharedDataStore.ConcurrentDictData.AddOrUpdate(
        key,
        "InitialValue",
        (k, oldValue) => $"{oldValue}+Updated");
    Console.WriteLine($"First call - AddOrUpdate returned: {value1}");
    
    var value2 = SharedDataStore.ConcurrentDictData.AddOrUpdate(
        key,
        "InitialValue",
        (k, oldValue) => $"{oldValue}+Updated");
    Console.WriteLine($"Second call - AddOrUpdate returned: {value2}");
    
    var value3 = SharedDataStore.ConcurrentDictData.AddOrUpdate(
        key,
        "InitialValue",
        (k, oldValue) => $"{oldValue}+Updated");
    Console.WriteLine($"Third call - AddOrUpdate returned: {value3}");
    
    Console.WriteLine($"\n? Each call updated the value sequentially!");
    
    await Task.CompletedTask;
}

async Task DemoTryUpdate()
{
    Console.WriteLine("\n--- Two tasks using TryUpdate with compare-and-swap ---");
    
    int key = 5000;
    SharedDataStore.ConcurrentDictData.TryAdd(key, "Version1");
    
    Console.WriteLine($"Starting value: {SharedDataStore.ConcurrentDictData[key]}");
    
    var task1 = Task.Run(() =>
    {
        Thread.Sleep(2);
        bool success = SharedDataStore.ConcurrentDictData.TryUpdate(key, "Version2-Task1", "Version1");
        return new { TaskId = 1, Success = success, Expected = "Version1", NewValue = "Version2-Task1" };
    });
    
    var task2 = Task.Run(() =>
    {
        Thread.Sleep(2);
        bool success = SharedDataStore.ConcurrentDictData.TryUpdate(key, "Version2-Task2", "Version1");
        return new { TaskId = 2, Success = success, Expected = "Version1", NewValue = "Version2-Task2" };
    });
    
    var results = await Task.WhenAll(task1, task2);
    
    foreach (var result in results)
    {
        if (result.Success)
            Console.WriteLine($"? Task {result.TaskId} WON - Successfully updated from '{result.Expected}' to '{result.NewValue}'");
        else
            Console.WriteLine($"? Task {result.TaskId} LOST - Value was not '{result.Expected}' (already modified)");
    }
    
    if (SharedDataStore.ConcurrentDictData.TryGetValue(key, out var finalValue))
    {
        Console.WriteLine($"Final value: {finalValue}");
        Console.WriteLine("? Only one update succeeded - atomic compare-and-swap!");
    }
}

void ShowAllData()
{
    Console.WriteLine("\n=== CURRENT DATA ===");
    
    Console.WriteLine($"\nConcurrentDictionary (Count: {SharedDataStore.ConcurrentDictData.Count}):");
    foreach (var kvp in SharedDataStore.ConcurrentDictData.Take(10))
    {
        Console.WriteLine($"  [{kvp.Key}] = {kvp.Value}");
    }
    if (SharedDataStore.ConcurrentDictData.Count > 10)
        Console.WriteLine($"  ... and {SharedDataStore.ConcurrentDictData.Count - 10} more");
    
    Console.WriteLine($"\nUnsafeDictionary (Count: {SharedDataStore.UnsafeDictionary.Count}):");
    try
    {
        foreach (var kvp in SharedDataStore.UnsafeDictionary.Take(10))
        {
            Console.WriteLine($"  [{kvp.Key}] = {kvp.Value}");
        }
        if (SharedDataStore.UnsafeDictionary.Count > 10)
            Console.WriteLine($"  ... and {SharedDataStore.UnsafeDictionary.Count - 10} more");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  ? ERROR reading: {ex.GetType().Name}");
    }
}

void ClearAllData()
{
    SharedDataStore.ConcurrentDictData.Clear();
    SharedDataStore.UnsafeDictionary.Clear();
    SharedDataStore.UnsafeList.Clear();
    SharedDataStore.UnsafeCounter = 0;
    SharedDataStore.SafeCounter = 0;
    Console.WriteLine("? All data cleared");
}
