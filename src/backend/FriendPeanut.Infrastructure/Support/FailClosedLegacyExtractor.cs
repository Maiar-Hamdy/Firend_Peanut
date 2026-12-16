using FriendPeanut.Application.Features.Support;

namespace FriendPeanut.Infrastructure.Support;

/// <summary>
/// Production legacy extractor placeholder (OPS-05): reports unsupported
/// instead of pretending to parse Access sources. Extraction requires the
/// Access provider and an identified authoritative source copy — both site
/// inputs that do not exist in this build. Staging/reconciliation over
/// already-extracted rows (LegacyImportService) is unaffected.
/// </summary>
public sealed class FailClosedLegacyExtractor : ILegacySourceExtractor
{
    public Task<ExtractionResult> ExtractAsync(string sourcePath, CancellationToken cancellationToken) =>
        Task.FromResult(new ExtractionResult(
            Supported: false,
            Reason: "Legacy Access extraction is unavailable: Access provider and authoritative source copy are not provisioned (OPS-05 external dependency).",
            Rows: []));
}
