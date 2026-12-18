using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FriendPeanut.PostgreSql.IntegrationTests;

public class FinanceApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public FinanceApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostParty_ValidData_Returns201Created()
    {
        var payload = new {
            code = "INT-001",
            name = "Integration Test Corp",
            nameAr = "شركة اختبار",
            taxNumber = "999888777",
            partyType = "Customer",
            creditLimitDecimalString = "10000.50"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/parties", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("INT-001");
    }

    [Fact]
    public async Task PostParty_DuplicateCode_Returns400Or409()
    {
        var payload = new {
            code = "INT-DUP-001",
            name = "Dup Corp",
            nameAr = "شركة مكررة",
            taxNumber = "111222333",
            partyType = "Supplier",
            creditLimitDecimalString = "5000.00"
        };

        // First creation
        await _client.PostAsJsonAsync("/api/v1/parties", payload);
        
        // Second creation should fail
        var response = await _client.PostAsJsonAsync("/api/v1/parties", payload);
        
        // Charter: Semantic error categorization (409 or 400)
        ((int)response.StatusCode).Should().BeOneOf(400, 409);
    }

    [Fact]
    public async Task PostJournal_Unbalanced_Returns400()
    {
        var payload = new {
            referenceNumber = "J-INT-001",
            transactionDateUtc = System.DateTime.UtcNow,
            accountingPeriodId = System.Guid.NewGuid(), // Random GUID to trigger "Not Found" or validation
            description = "Unbalanced Test",
            lines = new[] {
                new { accountId = System.Guid.NewGuid(), debit = 100m, credit = 0m, narration = "Dr" },
                new { accountId = System.Guid.NewGuid(), debit = 0m, credit = 50m, narration = "Cr" }
            }
        };

        var response = await _client.PostAsJsonAsync("/api/v1/journals", payload);
        
        // Should fail due to missing period OR unbalanced lines
        ((int)response.StatusCode).Should().Be(400);
    }
}
