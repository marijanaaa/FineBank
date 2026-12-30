using FineBank.Domain.Models.Accounts;
using FineBank.Domain.Models.BankConnections;
using FineBank.Domain.Models.Bills;

namespace FineBank.Application.CQRS.Bills.Responses;

public record BillResponseDto(
    Guid Id,
    string Name,
    BillFrequency Frequency,
    decimal Amount,
    DateOnly NextDueDate,
    DateOnly LastChargeDate,
    string? LogoUrl,
    string BankName,
    string AccountName,
    string? AccountLastDigits)
{
    public static BillResponseDto FromDomain(
        Bill bill, Account account, BankConnection connection, string? logoUrl) =>
        new(
            bill.Id,
            bill.Name,
            bill.Frequency,
            bill.Amount,
            bill.NextDueDate,
            bill.LastChargeDate,
            logoUrl,
            connection.BankName,
            account.Name,
            account.LastDigits);
}
