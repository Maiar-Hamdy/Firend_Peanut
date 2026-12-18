using FriendPeanut.Application.Interfaces;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Finance;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Application.Features.Finance;

public record PostJournalFromTemplateCommand(Guid SourceDocumentId, string TemplateCode) : IRequest<Guid>;

public class PostJournalFromTemplateHandler : IRequestHandler<PostJournalFromTemplateCommand, Guid>
{
    private readonly IApplicationDbContext _context;
    public PostJournalFromTemplateHandler(IApplicationDbContext context) { _context = context; }

    public async Task<Guid> Handle(PostJournalFromTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await _context.AccountingTemplates.FirstOrDefaultAsync(t => t.Code == request.TemplateCode, cancellationToken)
            ?? throw new DomainException("Accounting template not found.");

        // FIN-09 Acceptance: Unapproved templates return POLICY_PENDING instead of creating demo journals.
        if (!template.IsApproved)
        {
            throw new PolicyPendingException($"Accounting template '{request.TemplateCode}' is pending accountant approval.");
        }

        var journal = new JournalEntry(Guid.NewGuid(), request.SourceDocumentId, template.Version);
        _context.JournalEntries.Add(journal);
        await _context.SaveChangesAsync(cancellationToken);
        return journal.Id;
    }
}
