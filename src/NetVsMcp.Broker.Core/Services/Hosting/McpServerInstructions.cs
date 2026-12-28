namespace NetVsMcp.Broker.Services;

/// <summary>Usage guidance sent to every client when it initializes.</summary>
internal static class McpServerInstructions
{
    private const string CompactResults =
        "Tool results use reduced JSON without success/value wrappers. " +
        "Source paths are solution-relative when possible and locations use file:line:column. " +
        "Call failures set isError and retain an error message and any recovery metadata.";

    private const string Default =
        "Before using a tool family, read its guide with netvs_get_best_practices(guide); its Tool Order section lists what each dependent call needs first. " +
        "Tools that act in Visual Studio need a registered session: vs_list_sessions shows them. To open another Visual Studio, start devenv.exe yourself, not with vs_launch_instance. Pass the same session route to related calls. ";

    // The guide tool is not served from the web/UI endpoint, but the guide resources are.
    private const string WebAutomation =
        "Before using ui_* or web_*, read resource guide://netvsmcp/automate-visual-studio.md; its Tool Order section lists what each dependent call needs first. " +
        "Pass the same session route to related calls. ";

    public static string Create(bool webAutomation, bool compactResults) =>
        ((webAutomation ? WebAutomation : Default) + (compactResults ? CompactResults : string.Empty)).TrimEnd();
}
