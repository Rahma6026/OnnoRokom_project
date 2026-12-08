namespace TrainingInstitute.IntegrationTests;

[CollectionDefinition("PostgresIntegration", DisableParallelization = true)]
public sealed class PostgresIntegrationCollection : ICollectionFixture<PostgresApiFactory>;
