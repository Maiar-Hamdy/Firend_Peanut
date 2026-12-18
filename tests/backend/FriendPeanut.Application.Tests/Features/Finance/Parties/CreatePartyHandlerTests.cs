using FriendPeanut.Application.Features.Finance.Parties;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Shared;
using FluentAssertions;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Finance.Parties;

public class CreatePartyHandlerTests
{
    private readonly Mock<IPartyRepository> _repoMock;
    private readonly CreatePartyHandler _handler;

    public CreatePartyHandlerTests()
    {
        _repoMock = new Mock<IPartyRepository>();
        _handler = new CreatePartyHandler(_repoMock.Object);
    }

    [Fact]
    public async Task HandleAsync_HappyPath_CreatesPartyAndProfile()
    {
        var cmd = new CreatePartyCommand("CUST-001", "Acme", "أكمي", "123", "Customer", "5000.00");
        _repoMock.Setup(r => r.GetByCodeAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Party?)null);

        var result = await _handler.HandleAsync(cmd, CancellationToken.None);

        result.Should().NotBeNull();
        result.Code.Should().Be("CUST-001");
        result.CreditLimit.Should().Be(5000.00m);
        result.TaxNumber.Should().Be("123");
        
        // Verify both the Party and the FinancialProfile were saved
        _repoMock.Verify(r => r.AddAsync(It.IsAny<Party>(), It.IsAny<CancellationToken>()), Times.Once);
        _repoMock.Verify(r => r.AddFinancialProfileAsync(It.IsAny<PartyFinancialProfile>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_DuplicateCode_ThrowsDomainException()
    {
        var cmd = new CreatePartyCommand("CUST-001", "Acme", "أكمي", "123", "Customer", "5000.00");
        _repoMock.Setup(r => r.GetByCodeAsync("CUST-001", It.IsAny<CancellationToken>())).ReturnsAsync(new Party(Guid.NewGuid(), "CUST-001", "Old", "OldAr", PartyType.Customer));

        var act = () => _handler.HandleAsync(cmd, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*already exists*");
    }

    [Fact]
    public async Task HandleAsync_InvalidDecimal_ThrowsDomainException()
    {
        var cmd = new CreatePartyCommand("CUST-002", "Acme", "أكمي", "123", "Customer", "invalid");
        var act = () => _handler.HandleAsync(cmd, CancellationToken.None);
        await act.Should().ThrowAsync<DomainException>().WithMessage("*valid, non-negative decimal string*");
    }
}
