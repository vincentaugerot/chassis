using System.Xml.Linq;

namespace Chassis.Tests.Repository;

// What the projects of src/ may reference: NuGet packages, and the other packages of Chassis in src/. Never a project elsewhere,
// such as an application or a test project, nor an assembly by its path: each project of src/ becomes a NuGet package, and its
// dependencies must be packages too.
public static class PackageReferences
{
    public const string SolutionFile = "Chassis.slnx";

    // Every reference of the projects of src/ under the root of the repository that is neither a NuGet package nor another package of
    // Chassis, one sentence each, naming the project and the reference.
    public static IReadOnlyList<string> Forbidden(string repositoryRoot)
    {
        var sources = Path.Combine(repositoryRoot, "src");
        if (!Directory.Exists(sources))
            return [];

        return Directory.EnumerateFiles(sources, "*.csproj", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .SelectMany(project => ForbiddenIn(repositoryRoot, project))
            .ToList();
    }

    private static IEnumerable<string> ForbiddenIn(string repositoryRoot, string project)
    {
        var name = Relative(repositoryRoot, project);
        var document = XDocument.Load(project);

        foreach (var reference in document.Descendants().Where(element => element.Name.LocalName == "ProjectReference"))
        {
            var include = (string?)reference.Attribute("Include") ?? "";
            var target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(project)!, include.Replace('\\', '/')));
            var relative = Relative(repositoryRoot, target);
            if (!IsPackageOfChassis(relative))
                yield return $"{name} references the project {relative}, which is not a package of Chassis.";
        }

        foreach (var reference in document.Descendants().Where(element => element.Name.LocalName == "Reference"))
            yield return $"{name} references the assembly {(string?)reference.Attribute("Include")}, which is not a NuGet package.";
    }

    // src/Chassis.Name/Chassis.Name.csproj, and nothing else.
    private static bool IsPackageOfChassis(string relative)
    {
        var parts = relative.Split('/');
        return parts is ["src", var folder, var file] &&
            folder.StartsWith("Chassis.", StringComparison.Ordinal) &&
            file == folder + ".csproj";
    }

    private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

    // The root of the repository: the first folder above the tests that holds Chassis.slnx.
    public static string RepositoryRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFile)))
                return folder.FullName;
        }

        throw new InvalidOperationException($"No {SolutionFile} above {AppContext.BaseDirectory}.");
    }
}
