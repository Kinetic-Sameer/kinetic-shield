using System.Reflection;
using System.Xml.Linq;

namespace KineticShield.Architecture.Tests;

/// <summary>
/// Guards the clean architecture rule: dependencies point inwards, towards Domain.
///
///   Api ──► Application ──► Domain
///    └────► Infrastructure ──► Application
///
/// Two checks, because each catches what the other misses:
/// the .csproj check sees references even before any code uses them, and the
/// compiled assembly check sees what the code really depends on.
/// </summary>
public sealed class LayerDependencyTests
{
    private const string Domain = "KineticShield.Domain";
    private const string Application = "KineticShield.Application";
    private const string Infrastructure = "KineticShield.Infrastructure";
    private const string Api = "KineticShield.Api";

    public static TheoryData<string, string[]> AllowedProjectReferences => new()
    {
        { Domain, [] },
        { Application, [Domain] },
        { Infrastructure, [Application] },
        { Api, [Application, Infrastructure] },
    };

    [Theory]
    [MemberData(nameof(AllowedProjectReferences))]
    public void Project_references_follow_clean_architecture(string project, string[] expected)
    {
        var actual = ReadProjectReferences(project);

        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));
    }

    public static TheoryData<Assembly, string[]> ForbiddenAssemblyReferences => new()
    {
        { typeof(Domain.AssemblyReference).Assembly, [Application, Infrastructure, Api] },
        { typeof(Application.AssemblyReference).Assembly, [Infrastructure, Api] },
        { typeof(Infrastructure.AssemblyReference).Assembly, [Api] },
    };

    [Theory]
    [MemberData(nameof(ForbiddenAssemblyReferences))]
    public void Inner_layers_do_not_depend_on_outer_layers(Assembly assembly, string[] forbidden)
    {
        var referenced = assembly.GetReferencedAssemblies().Select(name => name.Name);

        Assert.Empty(referenced.Intersect(forbidden));
    }

    [Fact]
    public void Domain_depends_on_no_packages()
    {
        var csproj = XDocument.Load(ProjectFile(Domain));

        Assert.Empty(csproj.Descendants("PackageReference"));
    }

    private static IEnumerable<string> ReadProjectReferences(string project) =>
        XDocument.Load(ProjectFile(project))
            .Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(
                reference.Attribute("Include")!.Value.Replace('\\', Path.DirectorySeparatorChar)));

    private static string ProjectFile(string project) =>
        Path.Combine(RepoRoot.Value, "src", project, $"{project}.csproj");

    /// <summary>Walks up from the test's bin folder to the folder holding KineticShield.sln.</summary>
    private static readonly Lazy<string> RepoRoot = new(() =>
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "KineticShield.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Could not find KineticShield.sln above the test folder.");
    });
}
