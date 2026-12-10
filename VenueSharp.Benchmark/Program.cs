using System.Diagnostics;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

namespace VenueSharp.Benchmark
{
    [MemoryDiagnoser] // measures allocations
    [SimpleJob(BenchmarkDotNet.Jobs.RuntimeMoniker.Net10_0)] // adapt to .NET 10 if available in your environment
    public class MyClassBench
    {
        [GlobalSetup]
        public void Setup() { }

        [Benchmark(Baseline = true)]
        public void MethodUnderTest()
        {
            long startTime = Stopwatch.GetTimestamp();
            long endTime = Stopwatch.GetTimestamp();
        }
    }

    internal class Program
    {
        static void Main(string[] args)
        {
            var summary = BenchmarkRunner.Run<MyClassBench>();
            Console.WriteLine(summary);
        }
    }
}
