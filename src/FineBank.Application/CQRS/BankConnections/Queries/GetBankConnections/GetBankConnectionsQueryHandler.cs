using FineBank.Application.CQRS.BankConnections.Responses;
using FineBank.Application.Identity;
using FineBank.Domain.Models.BankConnections.Repositories;

namespace FineBank.Application.CQRS.BankConnections.Queries.GetBankConnections;

public class GetBankConnectionsQueryHandler(IBankConnectionRepository connectionRepository, ICurrentUser currentUser)
{
    public async Task<IReadOnlyList<BankConnectionResponseDto>> Handle(
        GetBankConnectionsQuery query, CancellationToken cancellationToken)
    {
        var connections = await connectionRepository.GetAllForUserAsync(currentUser.UserId, cancellationToken);
        return connections.Select(BankConnectionResponseDto.FromDomain).ToList();
    }
}
