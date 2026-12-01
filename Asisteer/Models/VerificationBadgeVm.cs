using Asisteer.Services;

namespace Asisteer.Models;

public sealed class VerificationBadgeVm
{
    public VerificationMark Mark { get; init; }
    public bool IsSelf { get; init; }
    public string Tip { get; init; } = "";
    public string? VerifiedEmail { get; init; }
    public string? DraftEmail { get; init; }
    public string? Error { get; init; }
    public bool Open { get; init; }
    public string ReturnPath { get; init; } = "/";
}
