using System;
using FluentAssertions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Finance;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Finance;

public class AccountingTemplatePolicyTests
{
    [Fact]
    public void EnsureApproved_WhenUnapproved_ThrowsPolicyPendingException()
    {
        var template = new AccountingTemplate(Guid.NewGuid(), "TPL-SALES", "SalesInvoice");

        var act = () => template.EnsureApproved();

        act.Should().Throw<PolicyPendingException>().WithMessage("*FIN-09*");
    }

    [Fact]
    public void EnsureApproved_WhenApproved_DoesNotThrow()
    {
        var template = new AccountingTemplate(Guid.NewGuid(), "TPL-SALES", "SalesInvoice");
        template.Approve("finance-lead");

        var act = () => template.EnsureApproved();

        act.Should().NotThrow();
    }
}
