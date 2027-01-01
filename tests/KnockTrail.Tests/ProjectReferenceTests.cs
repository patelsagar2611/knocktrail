using System.Xml.Linq;

namespace KnockTrail.Tests;

public sealed class ProjectReferenceTests
{
    [Fact]
    public void Only_the_api_and_the_demo_tool_refer_to_the_manufacturer_pack()
    {
        var root = FindRepositoryRoot();

        var projects = new[] { "src", "tools" }.SelectMany(folder =>
            Directory.GetFiles(Path.Combine(root, folder), "*.csproj", SearchOption.AllDirectories));

        var projectsUsingThePack = projects
            .Where(RefersToThePack)
            .Select(Path.GetFileNameWithoutExtension)
            .Order();

        Assert.Equal(["KnockTrail.Api", "KnockTrail.Demo"], projectsUsingThePack);
    }

    private static bool RefersToThePack(string projectFile) =>
        XDocument.Load(projectFile)
            .Descendants("ProjectReference")
            .Any(reference => reference.Attribute("Include")?.Value
                .EndsWith("KnockTrail.Pack.Manufacturer.csproj", StringComparison.OrdinalIgnoreCase) == true);

    private static string FindRepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "KnockTrail.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("KnockTrail.slnx was not found.");
    }
}
