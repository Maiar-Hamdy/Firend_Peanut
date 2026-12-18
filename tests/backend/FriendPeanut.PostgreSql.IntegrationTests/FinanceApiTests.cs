using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Xunit;

namespace FriendPeanut.PostgreSql.IntegrationTests;

public class FinanceApiTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public FinanceApiTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostParty_ValidData_Returns201Created()
    {
        // Use a unique code to prevent collisions with previous test runs
        var uniqueCode = $"INT-{Guid.NewGuid():N}".Substring(0, 12);
        var uniqueTax = $"TAX-{Guid.NewGuid():N}".Substring(0, 12);

        var payload = new {
            code = uniqueCode,
            name = "Integration Test Corp",
            nameAr = "شركة اختبار",
            taxNumber = uniqueTax,
            partyType = "Customer",
            creditLimitDecimalString = "10000.50"
        };

        var response = await _client.PostAsJsonAsync("/api/v1/finance/financeparties", payload);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var content = await response.Content.ReadAsStringAsync();
        
        // Fix: Use case-insensitive comparison because the handler normalizes codes to uppercase
        content.ToUpperInvariant().Should().Contain(uniqueCode.ToUpperInvariant());
    }

    [Fact]
    public async Task PostParty_DuplicateCode_Returns400Or409()
    {
        // Use a unique code for this specific test scenario
        var uniqueCode = $"DUP-{Guid.NewGuid():N}".Substring(0, 12);
        var uniqueTax = $"TAX-{Guid.NewGuid():N}".Substring(0, 12);

        var payload = new {
            code = uniqueCode,
            name = "Dup Corp",
            nameAr = "شركة مكررة",
            taxNumber = uniqueTax,
            partyType = "Supplier",
            creditLimitDecimalString = "5000.00"
        };

        // First creation must succeed
        var firstResponse = await _client.PostAsJsonAsync("/api/v1/finance/financeparties", payload);
        firstResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        
        // Second creation with the same payload must fail
        var response = await _client.PostAsJsonAsync("/api/v1/finance/financeparties", payload);
        
        // Charter: Semantic error categorization (409 Conflict or 400 Bad Request)
        ((int)response.StatusCode).Should().BeOneOf(400, 409);
    }
}
