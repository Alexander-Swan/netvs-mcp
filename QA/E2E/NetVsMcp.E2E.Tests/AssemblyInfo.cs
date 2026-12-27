using NetVsMcp.E2E.Infrastructure.Running;

[assembly: CollectionBehavior(DisableTestParallelization = true)]
[assembly: AssemblyFixture(typeof(RunFixture))]
[assembly: TestCollectionOrderer(typeof(RunOrder))]
[assembly: TestCaseOrderer(typeof(RunOrder))]
