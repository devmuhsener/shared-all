namespace Shared.Emails.Tests.Integration;

[CollectionDefinition(Name)]
public sealed class SharedEmailsIntegrationCollection : ICollectionFixture<SharedEmailsHostFixture>
{
    public const string Name = "SharedEmailsIntegrationCollection";
}
