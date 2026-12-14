using NetVsMcp.Vsix.Capabilities.Editing;
using EditorDocumentInfo = NetVsMcp.Vsix.Capabilities.Editing.EditorDocumentInfo;

namespace NetVsMcp.Vsix.Tests.Editing;

public class EditorCapabilityServiceDocumentCloseTests
{
    [Fact]
    public void CreateClosedDocumentInfo_ReturnsClosedSavedSnapshot()
    {
        var openDocument = new EditorDocumentInfo(
            "Program.cs",
            @"C:\Code\App\Program.cs",
            "CSharp",
            isOpen: true,
            isSaved: false);

        var closedDocument = EditorCapabilityService.CreateClosedDocumentInfo(openDocument);

        Assert.Equal(openDocument.Name, closedDocument.Name);
        Assert.Equal(openDocument.Path, closedDocument.Path);
        Assert.Equal(openDocument.Language, closedDocument.Language);
        Assert.False(closedDocument.IsOpen);
        Assert.True(closedDocument.IsSaved);
    }
}
