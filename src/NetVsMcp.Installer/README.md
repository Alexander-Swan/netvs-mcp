# Retired standalone broker installer

The standalone broker MSI is retired. This project is excluded from the solution and its build target reports an error instead of producing an installer. The source is retained as historical compatibility material.

Install the Visual Studio extension instead. It hosts the MCP endpoint directly, requires no broker application or tray process, and removes the old per-user startup entry and verified same-user broker processes on upgrade. See [current setup](../../docs/SETUP.md).

Development builds in the 2.4.x-dev line exercise the new architecture ahead of the planned 2.5 stable release. Stable release publication requires an explicit release decision.