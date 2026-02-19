using System.Collections.Concurrent;

namespace SharedLib;

public static class SharedDataStore
{
    // Thread-safe concurrent bag (correct usage)
    public static ConcurrentBag<string> ConcurrentBagData { get; } = new();
    
    // Thread-safe concurrent dictionary (correct usage)
    public static ConcurrentDictionary<int, string> ConcurrentDictData { get; } = new();
    
    // UNSAFE: Regular Dictionary - will cause race conditions!
    public static Dictionary<int, string> UnsafeDictionary { get; } = new();
    
    // UNSAFE: Regular List - will cause race conditions!
    public static List<string> UnsafeList { get; } = new();
    
    // Counter for demonstrating race conditions
    public static int UnsafeCounter = 0;
    
    // Thread-safe counter using Interlocked
    public static int SafeCounter = 0;
    
    // Lock object for manual synchronization
    public static readonly object LockObject = new();
}
