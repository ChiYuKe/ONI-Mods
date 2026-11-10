using System;
using System.Collections.Generic;
using CykModUI;

internal static class Program
{
    private static int passed;
    private static void Main()
    {
        Run("Initial binding, deduplication and unsubscribe", () =>
        {
            var state = new UIState<int>(10);
            var values = new List<int>();
            var binding = state.Subscribe(values.Add);
            state.Value = 10;
            state.Value = 11;
            binding.Dispose(); binding.Dispose();
            state.Value = 12;
            Check(string.Join(",", values) == "10,11");
        });
        Run("Model normalization never delivers a stale value", () =>
        {
            var state = new UIState<int>(0);
            using var normalize = state.Subscribe(value => { if (value > 100) state.Value = 100; });
            var values = new List<int>();
            using var observer = state.Subscribe(values.Add);
            state.Value = 200;
            Check(state.Value == 100 && string.Join(",", values) == "0,100");
        });
        Run("Failed initial binding removes its listener", () =>
        {
            var state = new UIState<int>(0);
            int calls = 0;
            try { state.Subscribe(_ => { calls++; throw new InvalidOperationException(); }); }
            catch (InvalidOperationException) { }
            state.Value = 1;
            Check(calls == 1);
        });
        Run("Closing an owner releases all model bindings", () =>
        {
            var state = new UIState<string>("initial");
            var scope = new UILifetime();
            int updates = 0;
            scope.Own(state.Subscribe(_ => updates++));
            state.Value = "open";
            scope.Dispose(); scope.Dispose();
            state.Value = "closed";
            Check(updates == 2);
        });
        Run("Cleanup continues after errors and runs in reverse order", () =>
        {
            var scope = new UILifetime();
            var order = new List<int>();
            scope.OnDispose(() => order.Add(1));
            scope.OnDispose(() => { order.Add(2); throw new InvalidOperationException(); });
            scope.OnDispose(() => order.Add(3));
            int errors = 0;
            try { scope.Dispose(); } catch (AggregateException error) { errors = error.InnerExceptions.Count; }
            Check(errors == 1 && string.Join(",", order) == "3,2,1");
            scope.Dispose();
        });
        Run("Binding attached during teardown is immediately released", () =>
        {
            var scope = new UILifetime();
            int cleaned = 0;
            scope.OnDispose(() => scope.OnDispose(() => cleaned++));
            scope.Dispose();
            Check(cleaned == 1);
        });
        Run("Failed notifications do not disable later updates", () =>
        {
            var state = new UIState<int>(0);
            using var binding = state.Subscribe(value => { if (value == 1) throw new InvalidOperationException(); });
            try { state.Value = 1; } catch (InvalidOperationException) { }
            int latest = 0;
            using var observer = state.Subscribe(value => latest = value);
            state.Value = 2;
            Check(latest == 2);
        });
        Run("Disposed bindings are skipped during an ongoing notification", () =>
        {
            var state = new UIState<int>(0);
            IDisposable second = null;
            using var first = state.Subscribe(value => { if (value == 1) second.Dispose(); });
            int updates = 0;
            second = state.Subscribe(value => { if (value > 0) updates++; });
            state.Value = 1;
            Check(updates == 0);
        });
        Run("Steady-state notifications allocate no managed bytes", () =>
        {
            var state = new UIState<int>(0);
            int latest = 0;
            using var first = state.Subscribe(value => latest = value);
            using var second = state.Subscribe(value => { });
            for (int i = 1; i <= 1024; i++) state.Value = i;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 1025; i <= 11024; i++) state.Value = i;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Check(latest == 11024 && allocated == 0);
            Console.WriteLine("  10,000 notifications / 2 listeners: " + allocated + " bytes (.NET 8)");
        });
        Run("Lazy content builds only when visited and is reused", () =>
        {
            int builds = 0;
            var content = new UILazyValue<object>(() => { builds++; return new object(); });
            Check(!content.IsCreated && builds == 0);
            object first = content.Value;
            Check(content.IsCreated && ReferenceEquals(first, content.Value) && builds == 1);
        });
        Run("Failed lazy construction may be retried", () =>
        {
            int attempts = 0;
            var content = new UILazyValue<int>(() => { if (++attempts == 1) throw new InvalidOperationException(); return 42; });
            try { _ = content.Value; } catch (InvalidOperationException) { }
            Check(!content.IsCreated && content.Value == 42 && attempts == 2);
        });
        Console.WriteLine($"Passed {passed} framework checks.");
    }
    private static void Check(bool condition) { if (!condition) throw new Exception("Assertion failed."); }
    private static void Run(string name, System.Action test) { test(); passed++; Console.WriteLine("PASS " + name); }
}
