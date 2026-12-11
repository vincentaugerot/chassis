namespace Chassis.Tests.Repository;

public sealed class PackageReferencesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("chassis-references-").FullName;

    [Fact]
    public void No_project_of_src_references_anything_but_NuGet_packages_and_other_packages_of_Chassis()
    {
        var forbidden = PackageReferences.Forbidden(PackageReferences.RepositoryRoot());

        forbidden.ShouldBeEmpty(string.Join(Environment.NewLine, forbidden));
    }

    [Theory]
    [InlineData("../../../app/src/Shop/Shop.csproj", "../app/src/Shop/Shop.csproj")]
    [InlineData("..\\..\\tests\\Chassis.Tests\\Chassis.Tests.csproj", "tests/Chassis.Tests/Chassis.Tests.csproj")]
    [InlineData("../Tools/Tools.csproj", "src/Tools/Tools.csproj")]
    public void Names_the_project_that_references_a_project_which_is_not_a_package_of_Chassis(string include, string target)
    {
        Write("Chassis.Email", $"""<ProjectReference Include="{include}" />""");

        PackageReferences.Forbidden(_root)
            .ShouldBe([$"src/Chassis.Email/Chassis.Email.csproj references the project {target}, which is not a package of Chassis."]);
    }

    [Fact]
    public void Names_the_project_that_references_an_assembly_by_its_path()
    {
        Write("Chassis.Pdf", """<Reference Include="Vendor.Fonts"><HintPath>../../lib/Vendor.Fonts.dll</HintPath></Reference>""");

        PackageReferences.Forbidden(_root)
            .ShouldBe(["src/Chassis.Pdf/Chassis.Pdf.csproj references the assembly Vendor.Fonts, which is not a NuGet package."]);
    }

    [Fact]
    public void Accepts_references_between_the_packages_of_Chassis_and_to_NuGet_packages()
    {
        Write("Chassis.Email.Resend", """
            <ProjectReference Include="../Chassis.Email/Chassis.Email.csproj" />
            <PackageReference Include="Fluid.Core" />
            """);

        PackageReferences.Forbidden(_root).ShouldBeEmpty();
    }

    private void Write(string project, string items)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "src", project)).FullName;
        File.WriteAllText(Path.Combine(folder, project + ".csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                {items}
              </ItemGroup>
            </Project>
            """);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
