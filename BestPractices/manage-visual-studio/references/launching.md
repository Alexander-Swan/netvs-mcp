# Starting And Closing Visual Studio

Start and close Visual Studio yourself, with your own shell or process tools. `vs_launch_instance` and `vs_close_instance` are **obsolete**: avoid them. They still work, but NetVsMcp runs inside Visual Studio, so they cannot start the first instance.

## Start

If no NetVsMcp endpoint answers, or `vs_list_sessions()` does not show the solution, infer the target instead of immediately asking the user to open it. Use the solution named by the user. Otherwise use the current workspace solution when exactly one `.sln` or `.slnx` is present. Ask only when multiple plausible solutions remain.

Find Visual Studio with `vswhere.exe`; do not assume a fixed install path. In PowerShell:

```powershell
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$devenv = & $vswhere -latest -prerelease -property productPath
$vs = Start-Process $devenv '"D:\Work\App\App.sln"' -PassThru
$vs.Id
```

Add `/RootSuffix Exp` to use the experimental profile. Start it detached, so that it does not close with your shell.

Then call `vs_list_sessions()` until a session has that `processId`; loading can take a minute. If none registers, ask the user to confirm that the extension is installed in that Visual Studio profile.

## Close

Close only an instance you started, or one the user asked you to close.

1. Save or explicitly discard its unsaved documents, and call `debug_stop` if it is debugging. Otherwise Visual Studio opens a prompt.
2. Request a normal window close: `(Get-Process -Id $vs.Id).CloseMainWindow()`.
3. Check that the process has ended. If it has not, look for a prompt with `dialog_list` and answer it with `dialog_respond`.

Never kill the process: that loses unsaved work. A timeout does not prove that it closed.
