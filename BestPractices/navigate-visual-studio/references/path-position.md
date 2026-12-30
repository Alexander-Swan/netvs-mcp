# Path And Position Conventions

Code navigation, `diagnostics_for_document`, `document_outline`, and breakpoint tools use `documentPath`. Other document/editor tools, including `document_diagnostics`, use `path`. Binding diagnostics use `target`; consult each schema.

Paths may be relative to the routed solution file's directory or absolute. Use forward slashes. If Windows backslashes must appear in JSON, escape them as `\\`.

`line` and `column` are 1-based, matching Visual Studio editor numbers. Position-based tools reject values below 1.

Position-based code-navigation tools take `documentPath`, `line`, and `column` as flat parameters, not a nested object. Editor insertion/selection/replacement use `path` and their own line/column or start/end coordinates.
