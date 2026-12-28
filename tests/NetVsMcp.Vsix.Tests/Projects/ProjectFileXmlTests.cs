using System.Linq;
using System.Text;
using System.Xml.Linq;
using NetVsMcp.Vsix.Capabilities.Projects;

namespace NetVsMcp.Vsix.Tests.Projects;

public class ProjectFileXmlTests
{
    private const string LfProject =
        "<Project Sdk=\"Microsoft.NET.Sdk\">\n" +
        "\n" +
        "  <!-- tests -->\n" +
        "  <PropertyGroup>\n" +
        "    <TargetFramework>net8.0</TargetFramework>\n" +
        "  </PropertyGroup>\n" +
        "\n" +
        "  <ItemGroup>\n" +
        "    <PackageReference Include=\"xunit\" Version=\"2.9.0\" />\n" +
        "  </ItemGroup>\n" +
        "\n" +
        "</Project>\n";

    private static byte[] Add(byte[] original, string? hintPath = null, string include = @"..\App\App.csproj")
    {
        var project = ProjectFileXml.Parse(original);
        project.AddItem("ProjectReference", include, hintPath);
        return project.Serialize();
    }

    private static byte[] AddThenRemove(byte[] original)
    {
        var project = ProjectFileXml.Parse(Add(original));
        project.RemoveItems(project.Document.Descendants().Where(element => element.Name.LocalName == "ProjectReference").ToArray());
        return project.Serialize();
    }

    private static string AddTo(string text) => Encoding.UTF8.GetString(Add(Encoding.UTF8.GetBytes(text)));

    [Fact]
    public void AFileInAnotherEncodingKeepsItsText()
    {
        var latin = Encoding.GetEncoding("iso-8859-1");
        var original = latin.GetBytes("<?xml version='1.0' encoding='iso-8859-1'?>\n" + LfProject.Replace("tests", "Café Zürich"));

        Assert.Contains("Café Zürich", latin.GetString(Add(original)));
        Assert.Equal(original, AddThenRemove(original));
    }

    [Fact]
    public void ALetterTheEncodingLacksIsWrittenAsAReference()
    {
        var latin = Encoding.GetEncoding("iso-8859-1");
        var original = latin.GetBytes("<?xml version='1.0' encoding='iso-8859-1'?>\n" + LfProject);

        var changed = ProjectFileXml.Parse(Add(original, include: @"..\Проект\App.csproj"));

        Assert.Equal(@"..\Проект\App.csproj", changed.Document.Descendants("ProjectReference").Single().Attribute("Include")!.Value);
    }

    // XmlWriter would normalize every one of these.
    [Theory]
    [InlineData("<Project Sdk='Microsoft.NET.Sdk'>", "<Project Sdk=\"Microsoft.NET.Sdk\">")]
    [InlineData("<!-- tests -->", "<!-- tests --><Import Project=\"a.props\"/>")]
    [InlineData("<!-- tests -->", "<!-- tests --><Import Project=\"a.props\"\n          Condition=\"'2' > '1'\" />")]
    [InlineData("<!-- tests -->", "<!-- a > b --><![CDATA[ <ItemGroup> ]]>&#32;<Empty></Empty>")]
    public void NothingButTheNewItemChanges(string replaced, string text)
    {
        var project = LfProject.Contains(replaced) ? LfProject.Replace(replaced, text) : LfProject.Replace(text, replaced);
        var original = Encoding.UTF8.GetBytes(project);
        var withoutItem = Encoding.UTF8.GetString(Add(original)).Split('\n').Where(line => !line.Contains("ProjectReference"));

        Assert.Equal(project, string.Join("\n", withoutItem));
        Assert.Equal(original, AddThenRemove(original));
    }

    private const string Bare = "<Project>\n  <PropertyGroup />\n</Project>\n";
    private const string Item = "<ProjectReference Include=\"..\\App\\App.csproj\" />";

    [Theory]
    [InlineData(Bare)]
    [InlineData("<Project>\n\t<PropertyGroup />\n</Project>")]
    [InlineData("<Project>\n\n  <PropertyGroup />\n\n</Project>\n")]
    [InlineData("<Project><PropertyGroup /></Project>")]
    public void TheFirstItemLeavesNothingBehind(string text)
    {
        var original = Encoding.UTF8.GetBytes(text);

        Assert.Equal(text, Encoding.UTF8.GetString(AddThenRemove(original)));
    }

    [Theory]
    [InlineData(Bare, "<Project>\n  <PropertyGroup />\n  <ItemGroup>\n    " + Item + "\n  </ItemGroup>\n</Project>\n")]
    [InlineData("<Project>\n\t<PropertyGroup />\n</Project>", "<Project>\n\t<PropertyGroup />\n\t<ItemGroup>\n\t\t" + Item + "\n\t</ItemGroup>\n</Project>")]
    [InlineData("<Project>\n  <ItemGroup />\n</Project>", "<Project>\n  <ItemGroup>\n    " + Item + "\n  </ItemGroup>\n</Project>")]
    [InlineData("<Project>\n  <ItemGroup>\n  </ItemGroup>\n</Project>", "<Project>\n  <ItemGroup>\n    " + Item + "\n  </ItemGroup>\n</Project>")]
    [InlineData("<Project>\n  <ItemGroup>\n    <!-- none -->\n  </ItemGroup>\n</Project>", "<Project>\n  <ItemGroup>\n    <!-- none -->\n    " + Item + "\n  </ItemGroup>\n</Project>")]
    [InlineData("<Project />", "<Project>\n  <ItemGroup>\n    " + Item + "\n  </ItemGroup>\n</Project>")]
    [InlineData("<Project>\n</Project>", "<Project>\n  <ItemGroup>\n    " + Item + "\n  </ItemGroup>\n</Project>")]
    [InlineData("<Project><PropertyGroup /></Project>", "<Project><PropertyGroup /><ItemGroup>" + Item + "</ItemGroup></Project>")]
    public void TheFirstItemIsLaidOutLikeTheRest(string text, string expected) =>
        Assert.Equal(expected, AddTo(text).Replace("\r\n", "\n"));

    [Fact]
    public void RemovingSeveralItemsKeepsTheOthers()
    {
        const string Text = "<Project>\n  <ItemGroup>\n    <R Include=\"a\" />\n    <R Include=\"b\">\n      <HintPath>x</HintPath>\n    </R>\n" +
            "    <R Include=\"c\" />\n  </ItemGroup>\n</Project>";
        var project = ProjectFileXml.Parse(Encoding.UTF8.GetBytes(Text));

        project.RemoveItems(project.Document.Descendants("R").Where(item => item.Attribute("Include")!.Value != "c").ToArray());

        Assert.Equal("<Project>\n  <ItemGroup>\n    <R Include=\"c\" />\n  </ItemGroup>\n</Project>", Encoding.UTF8.GetString(project.Serialize()));
    }

    [Fact]
    public void AddedTextIsEscapedAndCarriesItsHintPath()
    {
        var changed = ProjectFileXml.Parse(Add(Encoding.UTF8.GetBytes(Bare), @"lib\A&B.dll", "A&\"B\"<C>"));
        var item = changed.Document.Descendants("ProjectReference").Single();

        Assert.Equal("A&\"B\"<C>", item.Attribute("Include")!.Value);
        Assert.Equal(@"lib\A&B.dll", item.Element("HintPath")!.Value);
    }

    [Fact]
    public void AddThenRemove_LfFileWithoutBomOrDeclaration_IsByteIdentical()
    {
        var original = new UTF8Encoding(false).GetBytes(LfProject);

        Assert.Equal(original, AddThenRemove(original));
    }

    [Fact]
    public void AddThenRemove_CrlfFileWithBomAndDeclaration_IsByteIdentical()
    {
        var text = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\r\n" + LfProject.Replace("\n", "\r\n");
        var original = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray();

        Assert.Equal(original, AddThenRemove(original));
    }

    [Fact]
    public void AddedItem_UsesTheFileLineEndings()
    {
        var project = ProjectFileXml.Parse(Encoding.UTF8.GetBytes(LfProject));
        project.AddItem("ProjectReference", "a.csproj");

        var text = Encoding.UTF8.GetString(project.Serialize());

        Assert.DoesNotContain("\r", text);
        Assert.Contains("    <PackageReference Include=\"xunit\" Version=\"2.9.0\" />\n    <ProjectReference Include=\"a.csproj\" />\n  </ItemGroup>", text);
        Assert.False(text.StartsWith("<?xml"));
    }
}
