using System;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Reports;
using FriendPeanut.Domain.Shared;
using Xunit;

namespace FriendPeanut.Application.Tests;

public sealed class DomainTransitionTests
{
    [Fact]
    public void ExportJob_PendingJobCanBeCancelledOnce()
    {
        var job = new ExportJob(Guid.NewGuid(), Guid.NewGuid(), "executive-kpis");

        job.Cancel();

        Assert.Equal("Cancelled", job.Status);
        Assert.Throws<DomainException>(() => job.Cancel());
    }

    [Fact]
    public void ExportJob_ProcessingJobCannotBeCancelled()
    {
        var job = new ExportJob(Guid.NewGuid(), Guid.NewGuid(), "receipts-issues");
        job.MarkProcessing();

        Assert.Throws<DomainException>(() => job.Cancel());
        Assert.Equal("Processing", job.Status);
    }

    [Fact]
    public void ExportJob_FailedJobStoresBoundedReason()
    {
        var job = new ExportJob(Guid.NewGuid(), Guid.NewGuid(), "work-unit");
        var reason = new string('x', 900);

        job.MarkFailed(reason);

        Assert.Equal("Failed", job.Status);
        Assert.Equal("error:" + new string('x', 500), job.FileUrl);
    }

    [Fact]
    public void Party_UpdateReplacesLocalizedNamesAndType()
    {
        var party = new Party(Guid.NewGuid(), "C-100", "Old", "قديم", PartyType.Customer);

        party.Update("New", "جديد", PartyType.Both);

        Assert.Equal("New", party.Name);
        Assert.Equal("جديد", party.NameAr);
        Assert.Equal(PartyType.Both, party.Type);
    }
}
