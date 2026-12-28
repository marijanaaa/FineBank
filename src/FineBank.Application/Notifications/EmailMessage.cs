namespace FineBank.Application.Notifications;

public record EmailMessage(string To, string Subject, string Body)
{
    public override string ToString() => nameof(EmailMessage);
}
