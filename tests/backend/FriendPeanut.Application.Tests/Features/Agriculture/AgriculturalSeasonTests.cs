using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Shared;
using FluentAssertions;
using System;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Agriculture;

public class AgriculturalSeasonTests
{
    [Fact]
    public void AgriculturalSeason_Close_WhenEndDateBeforeStartDate_ShouldThrow()
    {
        // Arrange
        var season = new AgriculturalSeason(Guid.NewGuid(), "Season 2026", new DateTime(2026, 3, 1));

        // Act & Assert
        var act = () => season.Close(new DateTime(2026, 2, 1));
        act.Should().Throw<DomainException>()
            .WithMessage("*تاريخ الانتهاء يجب أن يكون بعد تاريخ البداية*");
    }

    [Fact]
    public void AgriculturalSeason_Close_WhenValid_ShouldMarkAsClosed()
    {
        // Arrange
        var season = new AgriculturalSeason(Guid.NewGuid(), "Season 2026", new DateTime(2026, 3, 1));

        // Act
        season.Close(new DateTime(2026, 10, 31));

        // Assert
        season.IsClosed.Should().BeTrue();
        season.Status.Should().Be(SeasonStatus.Closed);
        season.EndDate.Should().Be(new DateTime(2026, 10, 31));
    }

    [Fact]
    public void AgriculturalSeason_Reopen_WhenClosed_ShouldMarkAsActive()
    {
        // Arrange
        var season = new AgriculturalSeason(Guid.NewGuid(), "Season 2026", new DateTime(2026, 3, 1));
        season.Close(new DateTime(2026, 10, 31));

        // Act
        season.Reopen();

        // Assert
        season.IsClosed.Should().BeFalse();
        season.Status.Should().Be(SeasonStatus.Active);
        season.EndDate.Should().BeNull();
    }

    [Fact]
    public void AgriculturalSeason_ValidateNoOverlap_WhenOverlapping_ShouldThrow()
    {
        // Arrange
        var newSeason = new AgriculturalSeason(Guid.NewGuid(), "Season 2026B", new DateTime(2026, 6, 1));
        var existingStart = new DateTime(2026, 3, 1);
        var existingEnd = new DateTime(2026, 10, 31);

        // Act & Assert
        var act = () => newSeason.ValidateNoOverlap(existingStart, existingEnd);
        act.Should().Throw<DomainException>()
            .WithMessage("*overlaps*");
    }

    [Fact]
    public void AgriculturalSeason_ValidateNoOverlap_WhenNoOverlap_ShouldPass()
    {
        // Arrange
        var newSeason = new AgriculturalSeason(Guid.NewGuid(), "Season 2027", new DateTime(2027, 3, 1));
        var existingStart = new DateTime(2026, 3, 1);
        var existingEnd = new DateTime(2026, 10, 31);

        // Act & Assert
        var act = () => newSeason.ValidateNoOverlap(existingStart, existingEnd);
        act.Should().NotThrow();
    }
}
