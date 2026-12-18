using FriendPeanut.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

public class AccountingTemplateConfiguration : IEntityTypeConfiguration<AccountingTemplate>
{
    public void Configure(EntityTypeBuilder<AccountingTemplate> builder)
    {
        builder.ToTable("finance_accounting_templates");
        builder.Property(t => t.TemplateCode).HasMaxLength(100).IsRequired();
        builder.Property(t => t.SourceOperationType).HasMaxLength(100).IsRequired();
        builder.HasIndex(t => new { t.TemplateCode, t.Version }).IsUnique();
        builder.HasMany(t => t.Lines).WithOne().HasForeignKey(l => l.TemplateId);
    }
}

public class AccountingTemplateLineConfiguration : IEntityTypeConfiguration<AccountingTemplateLine>
{
    public void Configure(EntityTypeBuilder<AccountingTemplateLine> builder)
    {
        builder.ToTable("finance_accounting_template_lines");
    }
}
