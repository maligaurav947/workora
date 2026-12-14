public sealed record Login(string Workspace, string Email, string Password, string? Code = null)
{
    public bool IsValid() => Workspace is { Length: > 0 and <= 100 }
        && Email is { Length: > 0 and <= 254 }
        && Password is { Length: > 0 and <= 256 };

    public override string ToString() => "Login [redacted]";
}
