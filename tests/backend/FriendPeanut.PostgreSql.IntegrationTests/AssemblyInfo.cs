using Xunit;

// Integration tests share process-wide environment configuration (factory
// env vars) and one database; run them serially for deterministic results.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
