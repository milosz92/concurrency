using System.Threading.Channels;

// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");

Console.WriteLine("=== SYSTEM.THREADING.CHANNELS DEMO ===");
Console.WriteLine("Channels: Modern, high-performance producer-consumer pattern\n");
Console.WriteLine("Key concepts:");
Console.WriteLine("  • Unbounded: No limit on queue size (careful with memory!)");
Console.WriteLine("  • Bounded: Limited capacity, back-pressure when full\n");

while (true)
{
    Console.WriteLine("\nScenarios:");
    Console.WriteLine("1 - Unbounded Channel (no limit)");
    Console.WriteLine("2 - Bounded Channel with Wait (blocks when full)");
    Console.WriteLine("3 - Bounded Channel with DropWrite (drops when full)");
    Console.WriteLine("4 - Bounded Channel with DropOldest (removes oldest when full)");
    Console.WriteLine("5 - Single Producer, Multiple Consumers");
    Console.WriteLine("6 - Pipeline Pattern (multiple stages)");
    Console.WriteLine("exit - Exit");
    Console.Write("\n> ");
    
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input)) continue;
    
    switch (input)
    {
        case "1":
            await UnboundedDemo();
            break;
        case "2":
            await BoundedWaitDemo();
            break;
        case "3":
            await BoundedDropWriteDemo();
            break;
        case "4":
            await BoundedDropOldestDemo();
            break;
        case "5":
            await MultipleConsumersDemo();
            break;
        case "6":
            await PipelineDemo();
            break;
        case "exit":
            return;
        default:
            Console.WriteLine("Unknown command!");
            break;
    }
}

async Task UnboundedDemo()
{
    Console.WriteLine("\n--- Unbounded Channel ---");
    Console.WriteLine("No capacity limit - producer can write as fast as it wants\n");
    
    // Create unbounded channel
    var channel = Channel.CreateUnbounded<int>();
    
    // Producer: Fast writer (no blocking)
    var producer = Task.Run(async () =>
    {
        for (int i = 1; i <= 10; i++)
        {
            await channel.Writer.WriteAsync(i);
            Console.WriteLine($"📦 Producer: Wrote {i} (no waiting!)");
            await Task.Delay(100);
        }
        
        channel.Writer.Complete(); // Signal no more data
        Console.WriteLine("📦 Producer: Finished writing");
    });
    
    // Consumer: Slower reader
    var consumer = Task.Run(async () =>
    {
        await foreach (var item in channel.Reader.ReadAllAsync())
        {
            Console.WriteLine($"  📖 Consumer: Reading {item}...");
            await Task.Delay(300); // Slower than producer
            Console.WriteLine($"  ✓ Consumer: Processed {item}");
        }
    });
    
    await Task.WhenAll(producer, consumer);
    Console.WriteLine("\n✓ Demo completed!");
    Console.WriteLine("Notice: Producer finished quickly, consumer caught up later");
}

async Task BoundedWaitDemo()
{
    Console.WriteLine("\n--- Bounded Channel (Wait Strategy) ---");
    Console.WriteLine("Capacity: 3 items - Producer WAITS when full\n");
    
    // Create bounded channel with capacity of 3
    var channel = Channel.CreateBounded<int>(new BoundedChannelOptions(3)
    {
        FullMode = BoundedChannelFullMode.Wait // Default: blocks when full
    });
    
    var producer = Task.Run(async () =>
    {
        for (int i = 1; i <= 8; i++)
        {
            Console.WriteLine($"📦 Producer: Trying to write {i}...");
            await channel.Writer.WriteAsync(i); // Will WAIT if channel is full
            Console.WriteLine($"  ✓ Producer: Wrote {i} (Channel size now: ~{channel.Reader.Count})");
            await Task.Delay(200);
        }
        
        channel.Writer.Complete();
        Console.WriteLine("📦 Producer: Finished");
    });
    
    var consumer = Task.Run(async () =>
    {
        await Task.Delay(1000); // Start late to cause back-pressure
        Console.WriteLine("  📖 Consumer: Starting (late!)...\n");
        
        await foreach (var item in channel.Reader.ReadAllAsync())
        {
            Console.WriteLine($"  📖 Consumer: Processing {item}...");
            await Task.Delay(500); // Slow consumer
            Console.WriteLine($"  ✓ Consumer: Done with {item}");
        }
    });
    
    await Task.WhenAll(producer, consumer);
    Console.WriteLine("\n✓ Demo completed!");
    Console.WriteLine("Notice: Producer slowed down when channel was full (back-pressure)");
}

async Task BoundedDropWriteDemo()
{
    Console.WriteLine("\n--- Bounded Channel (DropWrite Strategy) ---");
    Console.WriteLine("Capacity: 3 items - NEW writes are DROPPED when full\n");
    
    var channel = Channel.CreateBounded<int>(new BoundedChannelOptions(3)
    {
        FullMode = BoundedChannelFullMode.DropWrite // Drop new items when full
    });
    
    var producer = Task.Run(async () =>
    {
        for (int i = 1; i <= 10; i++)
        {
            bool written = channel.Writer.TryWrite(i);
            if (written)
            {
                Console.WriteLine($"✓ Producer: Wrote {i}");
            }
            else
            {
                Console.WriteLine($"✗ Producer: DROPPED {i} (channel full!)");
            }
            await Task.Delay(100);
        }
        
        channel.Writer.Complete();
        Console.WriteLine("📦 Producer: Finished");
    });
    
    var consumer = Task.Run(async () =>
    {
        await Task.Delay(500); // Start late
        Console.WriteLine("  📖 Consumer: Starting...\n");
        
        await foreach (var item in channel.Reader.ReadAllAsync())
        {
            Console.WriteLine($"  📖 Consumer: Got {item}");
            await Task.Delay(300);
        }
    });
    
    await Task.WhenAll(producer, consumer);
    Console.WriteLine("\n✓ Demo completed!");
    Console.WriteLine("Notice: Some items were dropped (not all 1-10 were processed)");
}

//async Task BoundedDropOldestDemo()
//{
//    Console.WriteLine("\n--- Bounded Channel (DropOldest Strategy) ---");
//    Console.WriteLine("Capacity: 3 items - OLDEST items are DROPPED when full\n");
    
//    var channel = Channel.CreateBounded<int>(new BoundedChannelOptions(3)
//    {
//        FullMode = BoundedChannelFullMode.DropOldest // Remove oldest item when full
//    });
    
//    var producer = Task.Run(async () =>
//    {
//        for (int i = 1; i <= 10; i++)
//        {
//            await channel.Writer.WriteAsync(i); // Always succeeds
//            Console.WriteLine($"📦 Producer: Wrote {i} (may have dropped oldest)");
//            await Task.Delay(100);
//        }
        
//        channel.Writer.Complete();
//        Console.WriteLine("📦 Producer: Finished");
//    });
    
//    var consumer = Task.Run(async () =>
//    {
//        await Task.Delay(800); // Start late
//        Console.WriteLine("  📖 Consumer: Starting...\n");
        
//        await foreach (var item in channel.Reader.ReadAllAsync())
//        {
//            Console.WriteLine($"  📖 Consumer: Got {item}");
//            await Task.Delay(200);
//        }
//    });
    
//    await Task.WhenAll(producer, consumer);
//    Console.WriteLine("\n✓ Demo completed!");
//    Console.WriteLine("Notice: Consumer only got the MOST RECENT items (oldest were dropped)");
//}

//async Task MultipleConsumersDemo()
//{
//    Console.WriteLine("\n--- Single Producer, Multiple Consumers ---");
//    Console.WriteLine("One producer, 3 competing consumers\n");
    
//    var channel = Channel.CreateUnbounded<int>();
    
//    var producer = Task.Run(async () =>
//    {
//        for (int i = 1; i <= 12; i++)
//        {
//            await channel.Writer.WriteAsync(i);
//            Console.WriteLine($"📦 Producer: Wrote {i}");
//            await Task.Delay(100);
//        }
        
//        channel.Writer.Complete();
//        Console.WriteLine("📦 Producer: Finished");
//    });
    
//    // 3 consumers competing for items
//    var consumers = Enumerable.Range(1, 3).Select(consumerId => 
//        Task.Run(async () =>
//        {
//            await foreach (var item in channel.Reader.ReadAllAsync())
//            {
//                Console.WriteLine($"  🔷 Consumer {consumerId}: Processing {item}");
//                await Task.Delay(300);
//                Console.WriteLine($"  ✓ Consumer {consumerId}: Done with {item}");
//            }
//            Console.WriteLine($"  🔷 Consumer {consumerId}: Exiting");
//        })
//    ).ToList();
    
//    await producer;
//    await Task.WhenAll(consumers);
    
//    Console.WriteLine("\n✓ Demo completed!");
//    Console.WriteLine("Notice: Each item was processed by exactly ONE consumer (no duplicates)");
//}

async Task PipelineDemo()
{
    Console.WriteLine("\n--- Pipeline Pattern ---");
    Console.WriteLine("Stage 1: Generate numbers → Stage 2: Square them → Stage 3: Display\n");
    
    var channel1 = Channel.CreateBounded<int>(5);
    var channel2 = Channel.CreateBounded<int>(5);
    
    // Stage 1: Generator
    var stage1 = Task.Run(async () =>
    {
        for (int i = 1; i <= 6; i++)
        {
            await channel1.Writer.WriteAsync(i);
            Console.WriteLine($"[Stage 1] Generated: {i}");
            await Task.Delay(200);
        }
        channel1.Writer.Complete();
        Console.WriteLine("[Stage 1] Complete");
    });
    
    // Stage 2: Transformer (square the numbers)
    var stage2 = Task.Run(async () =>
    {
        await foreach (var number in channel1.Reader.ReadAllAsync())
        {
            var squared = number * number;
            await channel2.Writer.WriteAsync(squared);
            Console.WriteLine($"  [Stage 2] Transformed: {number} → {squared}");
            await Task.Delay(150);
        }
        channel2.Writer.Complete();
        Console.WriteLine("  [Stage 2] Complete");
    });
    
    // Stage 3: Consumer
    var stage3 = Task.Run(async () =>
    {
        await foreach (var result in channel2.Reader.ReadAllAsync())
        {
            Console.WriteLine($"    [Stage 3] Final result: {result}");
            await Task.Delay(100);
        }
        Console.WriteLine("    [Stage 3] Complete");
    });
    
    await Task.WhenAll(stage1, stage2, stage3);
    
    Console.WriteLine("\n✓ Pipeline completed!");
    Console.WriteLine("Notice: Data flowed through 3 stages independently");
}
