using ArchUnitNET.Domain;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.Loader;
using MemeCoinExchange.Core.Database;
using Microsoft.EntityFrameworkCore;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace MemeCoinExchange.Tests.Boundaries;

/// <summary>
/// The rules in docs/architecture-steering.md that keep features apart. Each failure says what to do instead,
/// because whoever breaks a rule (a student or their agent) needs the fix, not just the verdict.
/// </summary>
public sealed class BoundaryTests
{
    private const string Features = @"MemeCoinExchange\.Features";

    private static readonly Architecture App =
        new ArchLoader().LoadAssemblies(typeof(ExchangeDbContext).Assembly).Build();

    /// <summary>Every feature in the app: each namespace directly under <c>MemeCoinExchange.Features</c>.</summary>
    public static TheoryData<string> FeatureNames() =>
        new(typeof(ExchangeDbContext).Assembly.GetTypes()
            .Select(type => type.Namespace?.Split('.'))
            .Where(parts => parts is ["MemeCoinExchange", "Features", _, ..])
            .Select(parts => parts![2])
            .Distinct()
            .Order());

    [Fact]
    public void Core_never_depends_on_a_feature()
    {
        var rule = Types().That().ResideInNamespaceMatching(@"^MemeCoinExchange\.Core(\..*)?$")
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching($@"^{Features}(\..*)?$"));

        AssertHolds(rule,
            "Core is domain-ignorant and never depends on a feature. Move the code into the feature that owns " +
            "its concept, or have Core take what it needs as a parameter.");
    }

    [Theory]
    [MemberData(nameof(FeatureNames))]
    public void Other_features_reach_a_feature_only_through_its_facade(string feature)
    {
        var inside = $@"^{Features}\.{feature}(\..*)?$";
        var outside = $@"^MemeCoinExchange\.(Features\.(?!{feature}(\.|$))\w+|Seed)(\..*)?$";

        var rule = Types().That().ResideInNamespaceMatching(outside)
            .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(inside).And().AreNotPublic());

        AssertHolds(rule,
            $"Other features and the seed may use only the {feature} feature's public façade. Call a public " +
            $"service or type of {feature} instead, or, if {feature} should offer what you need, make it public " +
            $"there and list it under Public façade in Features/{feature}/README.md.");
    }

    [Fact]
    public void Endpoints_never_touch_the_DbContext()
    {
        var rule = Types().That().HaveFullNameMatching($@"^{Features}\.\w+\.\w+Endpoints([+/].*)?$")
            .Should().NotDependOnAny(Types(true).That().AreAssignableTo(typeof(DbContext))
                .Or().ResideInNamespaceMatching(@"^Microsoft\.EntityFrameworkCore(\..*)?$"));

        AssertHolds(rule,
            "Endpoints parse the request, call one service and shape the response. Move the query or write " +
            "into a method on the feature's service, and call that from the endpoint.");
    }

    [Fact]
    public void No_type_is_a_grab_bag()
    {
        var rule = Types().That().ResideInNamespaceMatching(@"^MemeCoinExchange(\..*)?$")
            .And().DoNotResideInNamespaceMatching(@"^MemeCoinExchange\.Migrations(\..*)?$")
            .Should().NotHaveNameMatching(@"(Utils?|Helpers?|Extensions)$|^Common")
            .AndShould().NotResideInNamespaceMatching(@"\.(Utils?|Helpers?|Common|Extensions)(\.|$)");

        AssertHolds(rule,
            "No Utils, Helpers, Common or Extensions types or namespaces. Name the class for the concept it " +
            "serves (UsersEndpoints, CurrentUserCookie) and put it in the feature that owns that concept, " +
            "or in Core when every feature uses it alike and none owns it.");
    }

    private static void AssertHolds(TypesShouldConjunction rule, string whatToDoInstead)
    {
        var violations = rule.Evaluate(App).Where(result => !result.Passed).Select(result => result.Description);
        var listed = string.Join(Environment.NewLine, violations.Select(violation => $"  - {violation}"));
        if (listed.Length > 0)
        {
            var newLine = Environment.NewLine;
            Assert.Fail($"{whatToDoInstead}{newLine}{newLine}Broken by:{newLine}{listed}");
        }
    }
}
