using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using Xunit;

// Integration tests share process-wide environment configuration (factory
// env vars) and one database; run them serially for deterministic results.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
