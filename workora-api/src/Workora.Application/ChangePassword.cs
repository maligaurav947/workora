public sealed record ChangePassword(string CurrentPassword, string NewPassword)
{
    public override string ToString() => nameof(ChangePassword);
}
