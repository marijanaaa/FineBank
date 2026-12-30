namespace FineBank.Domain.Models.BankConnections;

public enum BankConnectionStatus
{
    Loading,
    Ready,
    ReconnectRequired,
    ConnectAgainRequired
}
