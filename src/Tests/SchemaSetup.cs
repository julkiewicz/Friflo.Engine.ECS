using Friflo.Engine.ECS;
using NUnit.Framework;

// ReSharper disable once CheckNamespace
/// <summary>
/// The schema must be created explicitly before the first <see cref="EntityStore"/>.
/// Creates it once for the whole test run, from the loaded assemblies (this one included).
/// </summary>
[SetUpFixture]
public class SchemaSetup
{
    [OneTimeSetUp]
    public void CreateSchema() {
        SchemaBootstrap.InitializeFromLoadedAssemblies();
    }
}
