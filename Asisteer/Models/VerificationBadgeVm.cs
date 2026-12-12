using Asisteer.Data;
using Asisteer.Services;

namespace Asisteer.Models;

public sealed class VerificationBadgeVm
{
    public VerificationMark Mark { get; init; }
    public bool IsSelf { get; init; }
    public string Tip { get; init; } = "";
    public string? VerifiedEmail { get; init; }
    /// <summary>Belgeyle doğrulandıysa belgenin türü.</summary>
    public VerificationDocKind? DocumentKind { get; init; }
    public string? DraftEmail { get; init; }
    public string? Error { get; init; }
    public bool Open { get; init; }
    public string ReturnPath { get; init; } = "/";
}
