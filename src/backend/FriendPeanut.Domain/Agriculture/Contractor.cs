using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

/// <summary>
/// AGR-CONTRACTOR: External contractor providing agricultural labor/services.
/// Links to labor records, trips, and stock movements.
/// </summary>
public class Contractor : AggregateRoot
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? ContactPerson { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? TaxId { get; private set; }
    public string? BankAccount { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime? DeactivatedAt { get; private set; }
    public string? DeactivationReason { get; private set; }
    
    private readonly List<LaborRecord> _laborRecords = new();
    public IReadOnlyCollection<LaborRecord> LaborRecords => _laborRecords.AsReadOnly();
    
    private Contractor() { } // EF Core
    
    public Contractor(string code, string name)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Contractor code is required", nameof(code));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Contractor name is required", nameof(name));
        
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
    }
    
    public void UpdateContact(string? contactPerson, string? phone, string? email, string? address)
    {
        ContactPerson = contactPerson;
        PhoneNumber = phone;
        Email = email;
        Address = address;
    }
    
    public void UpdateFinancialInfo(string? taxId, string? bankAccount)
    {
        TaxId = taxId;
        BankAccount = bankAccount;
    }
    
    public void Deactivate(string reason)
    {
        if (!IsActive)
            throw new InvalidOperationException("Contractor is already deactivated");
        
        IsActive = false;
        DeactivatedAt = DateTime.UtcNow;
        DeactivationReason = reason;
    }
    
    public void Reactivate()
    {
        if (IsActive)
            throw new InvalidOperationException("Contractor is already active");
        
        IsActive = true;
        DeactivatedAt = null;
        DeactivationReason = null;
    }
}