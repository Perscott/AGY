using System;
using System.Collections.Generic;

namespace SevenEmbers.Core.Tests
{
    public static class Assert
    {
        public static void True(bool cond, string msg = "")
        {
            if (!cond) throw new Exception("Assert.True failed: " + msg);
        }

        public static void False(bool cond, string msg = "")
        {
            if (cond) throw new Exception("Assert.False failed: " + msg);
        }

        public static void Equal<T>(T expected, T actual, string msg = "")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception($"Assert.Equal failed ({msg}): expected <{expected}>, got <{actual}>");
        }

        public static void Near(float expected, float actual, float tol = 0.01f, string msg = "")
        {
            if (Math.Abs(expected - actual) > tol)
                throw new Exception($"Assert.Near failed ({msg}): expected <{expected}> (+/-{tol}), got <{actual}>");
        }
    }

    public static class Program
    {
        public static int Main()
        {
            var tests = AllCoreTests.GetTests();
            int passed = 0;
            int failed = 0;

            foreach (var (name, body) in tests)
            {
                try
                {
                    body();
                    passed++;
                    Console.WriteLine($"[PASS] {name}");
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine($"[FAIL] {name} -> {ex.Message}");
                }
            }

            Console.WriteLine($"\nSummary: {passed}/{tests.Count} passed, {failed} failed.");
            return failed == 0 ? 0 : 1;
        }
    }
}
