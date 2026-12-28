using System.Reflection;

using FineBank.Application.Configurations;
using FineBank.Domain.Exceptions;
using FineBank.Infrastructure.DAL.PostgreSql.Configurations;
using FineBank.Infrastructure.Notifications.Email.Configurations;
using FineBank.Infrastructure.OpenBanking.Plaid.Configurations;

using NetArchTest.Rules;

namespace FineBank.Architecture.Tests;

[TestFixture]
public class LayerDependencyTests
{
    private const string Application = "FineBank.Application";
    private const string Infrastructure = "FineBank.Infrastructure";
    private const string Presentation = "FineBank.Presentation";

    private static readonly TestCaseData[] _forbiddenDependencies =
    [
        new(typeof(DomainException).Assembly,
            new[] { Application, Infrastructure, Presentation, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Wolverine" }),
        new(typeof(ApplicationModule).Assembly,
            new[] { Infrastructure, Presentation, "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore" }),
        new(typeof(DalModule).Assembly, new[] { Presentation, "FineBank.Infrastructure.Notifications", "FineBank.Infrastructure.OpenBanking" }),
        new(typeof(EmailModule).Assembly,
            new[] { Presentation, "FineBank.Infrastructure.DAL", "FineBank.Infrastructure.OpenBanking" }),
        new(typeof(PlaidModule).Assembly,
            new[] { Presentation, "FineBank.Infrastructure.DAL", "FineBank.Infrastructure.Notifications" })
    ];

    [TestCaseSource(nameof(_forbiddenDependencies))]
    public void Given_Layer_When_DependenciesAreChecked_Then_ItUsesNoForbiddenLayer(Assembly assembly, string[] forbidden)
    {
        var types = Types.InAssembly(assembly);

        var result = types.ShouldNot().HaveDependencyOnAny(forbidden).GetResult();

        Assert.That(result.FailingTypeNames ?? [], Is.Empty);
    }
}
