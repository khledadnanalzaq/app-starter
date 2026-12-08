namespace AppStarter.Tests.Api;

/// <summary>
/// All API test classes share ONE running API and ONE database (starting the API takes a moment, so we do it once).
/// Because they share data, every test makes its own data (a new user with a random e-mail, its own banner titles)
/// and never assumes the database is empty.
/// </summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
