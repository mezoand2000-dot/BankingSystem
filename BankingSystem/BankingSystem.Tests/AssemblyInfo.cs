using Xunit;

// The tests share one SQLite file, so they run one after another
[assembly: CollectionBehavior(DisableTestParallelization = true)]
