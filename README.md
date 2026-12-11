# JsonPick

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE.txt)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4.svg)](https://dotnet.microsoft.com/)
[![Platform: Windows](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4.svg)](#getting-started)

**JsonPick** is a lightweight, free, open-source Windows desktop utility (built with .NET 10 and Fluent 2 design) that turns raw JSON into ready-to-run extraction queries and code.

Paste or type any JSON payload, click the field(s) or array values you want to extract, verify the output immediately in the live preview, and copy the generated command or code for **`jq`**, **Python**, **PowerShell**, **JSONPath**, **JMESPath**, **JavaScript / TypeScript**, **C#**, **SQL**, **Go (`gjson`)**, or **`yq`**.


JsonPick processes all JSON locally on your machine.

- No data is transmitted externally.
- No telemetry is collected.
- No internet connection is required.
- JsonPick does not upload, store, or share JSON content.
- JsonPick generates extraction queries and code snippets only.
- JsonPick does not execute generated code, scripts, commands, or queries.

This makes JsonPick suitable for working with sensitive or proprietary JSON data that should remain on the local device.


---

## Features

- **Paste, Type & Pretty-Print JSON** — Live debounced JSON parsing with inline line/column error reporting and one-click pretty-printing.
- **Two Ways to Pick Fields**
  - **Fields (Extract Values)**: Flat, searchable table of every extractable field and array—clicking `"name"` on `{"name": ["Alice", "Bob", "Charlie"]}` immediately generates `.name[]` to extract all 3 items.
  - **JSON Tree**: Full collapsible JSON hierarchy with blue **`[*] (all N items)`** wildcard nodes at the top of every array plus individual `[0]`, `[1]`, … indices.
- **Multi-Field Extraction** — Check multiple fields to combine them as **Lines / Tuple**, **Array / List**, or **Object / Dict**, automatically piping shared array prefixes (e.g., `.users[] | {id: .id, "first-name": .["first-name"]}`).
- **Safe Quoting & Escaping** — Automatically handles keys containing hyphens, dots, spaces, leading digits, or quotes across Bash, PowerShell, Windows CMD, SQL dialects, and programming languages.
- **Instant Local Value Preview** — Simulates extraction directly against the pasted JSON so you can confirm the result before copying—no external CLI tools required.
- **Fluent 2 Light & Dark Themes** — Follows your Windows system theme on startup with a one-click **Light / Dark** toggle and Windows 11 DWM title bar styling.
- **Built-In Help (`F1`)** — In-app walkthrough, real-world use cases, CLI reference, and tips.
- **Command-Line Interface (CLI)** — Invoke `JSONhelper.exe` directly from PowerShell, CMD, or scripts with file, inline JSON, or piped stdin input to print generated queries, code, or extracted previews.
- **Zero External Dependencies** — Built purely on .NET 10 (`System.Text.Json` + WinForms).

---

## Supported Targets

Given:

```json
{
  "name": ["Alice", "Bob", "Charlie"],
  "users": [
    { "id": 101, "first-name": "Alice", "roles": ["admin", "developer"] },
    { "id": 102, "first-name": "Bob", "roles": ["viewer"] }
  ]
}
```

Selecting **`first-name`** under `users[]` generates:

| Target | Generated Expression / Path | Output Options |
|---|---|---|
| **jq** | `.users[]["first-name"]` | `-r`, `-c`, Bash / PowerShell / Windows CMD (file & inline), Filter only |
| **Python** | `[user["first-name"] for user in data["users"]]` | Safe `.get()`, File / Inline script, `python -c` one-liner, Expression only |
| **PowerShell** | `$data.users.'first-name'` | `ConvertFrom-Json` File / Inline script, One-liner, `Select-Object` multi-field |
| **JSONPath** | `$.users[*]['first-name']` | Standard JSONPath, `kubectl -o jsonpath`, PostgreSQL `jsonb_path_query`, MySQL / SQLite `JSON_EXTRACT` |
| **JMESPath** | `users[]."first-name"` | AWS CLI `--query`, Azure CLI `--query`, JMESPath only |
| **JS / TS** | `data.users.map(user => user["first-name"])` | Optional chaining (`?.`), Node.js File / Inline script, `node -e` one-liner, `.flatMap()` |
| **C#** | `root["users"]!.AsArray().Select(user => user["first-name"])` | Null-safe (`?.`), `System.Text.Json.Nodes` File / Inline script, `SelectMany` |
| **SQL** | `jsonb_path_query_array` / `OPENJSON` / `json_each` | PostgreSQL (`jsonb`), SQL Server (T-SQL), MySQL, SQLite |
| **Go** | `users.#.first-name` | `tidwall/gjson` File / Inline Go code (`Get` / `GetMany` / `@flatten`), Path only |
| **yq** | `.users[]["first-name"]` | `-o=json`, Bash / PowerShell / Windows CMD (file & inline), Filter only |

---

## Common Use Cases

- **Extract every value in an array** — Click `name` on `{"name": ["Alice", "Bob", "Charlie"]}` → `jq -r '.name[]' data.json`, Python `data["name"]`, or PowerShell `$data.name`.
- **Extract multiple columns per object** — Check `id` and `first-name`, set **Multi-field** to **Object / Dict**:
  - `jq`: `.users[] | {id: .id, "first-name": .["first-name"]}`
  - Python: `[{"id": user["id"], "first-name": user["first-name"]} for user in data["users"]]`
  - PowerShell: `$data.users | Select-Object id, 'first-name'`
  - JMESPath: `users[].{id: id, "first-name": "first-name"}`
- **Build cloud & Kubernetes CLI queries** — Paste JSON output from `aws`, `az`, or `kubectl` and grab the exact `--query` (JMESPath) or `-o jsonpath` expression.
- **Query JSON columns in SQL** — Paste a sample payload and generate PostgreSQL `CROSS JOIN LATERAL jsonb_array_elements(...)`, SQL Server `CROSS APPLY OPENJSON(...)`, MySQL `JSON_EXTRACT(...)`, or SQLite `json_each(...)` queries.
- **Flatten nested arrays** — Click `roles` under `users[].roles[]` to generate `.users[].roles[]` (`jq`), `[role for user in data["users"] for role in user["roles"]]` (Python), `data.users.flatMap(user => user.roles)` (JS/TS), or `users.#.roles|@flatten` (Go `gjson`).

---

## Command-Line Usage (CLI)

Use the included `jsonpick.cmd` console wrapper (copied alongside `JSONhelper.exe` in the build output) or invoke `JSONhelper.exe` directly to list fields or output generated extraction queries, scripts, or previews without launching the GUI:

```powershell
# List all extractable fields and paths in a file
.\jsonpick.cmd -i data.json --list-fields

# Generate a jq command for an array or nested field
.\jsonpick.cmd -i data.json -f name -t jq -r

# Generate null-safe Python code for a field inside an array of objects
.\jsonpick.cmd -i data.json -f first-name -t python --safe

# Multi-field AWS CLI JMESPath query
.\jsonpick.cmd -i data.json -f id -f first-name --multi object -t jmespath --jmespath-target aws

# Generate a SQL Server OPENJSON / JSON_VALUE query
.\jsonpick.cmd -i data.json -f first-name -t sql --dialect sqlserver

# Pipe JSON from stdin and print just the expression (--mode expr) or values (--mode preview)
Get-Content data.json -Raw | .\jsonpick.cmd -f name -t powershell --mode expr
'{"name":["Alice","Bob","Charlie"]}' | .\jsonpick.cmd -f name -r --mode preview

# Open the GUI pre-loaded with a JSON file
.\jsonpick.cmd --gui -i data.json
```

Run `.\jsonpick.cmd --help` to see all flags (`--target`, `--mode`, `--multi`, `--shell`, `--format`, `--dialect`, `--jsonpath-target`, `--jmespath-target`, `--raw`, `--compact`, `--safe`, `--all-items`).

---

## Getting Started

### Download & Use (Release ZIP)

Download the latest release ZIP from the **Releases** page and extract it—no .NET runtime installation required. Each release ZIP includes:

- `JSONhelper.exe` — Standalone self-contained Windows application (GUI & CLI)
- `jsonpick.cmd` — Command-line wrapper for PowerShell and CMD
- `data.json` — Ready-to-use sample JSON file for testing
- `EXAMPLE.md` — Guided GUI walkthrough and copy-pasteable CLI examples using `data.json`

### Build from Source

#### Prerequisites

- Windows 10 or Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

#### Build & Run (CLI)

```powershell
git clone https://github.com/<your-username>/JSONhelper.git
cd JSONhelper
dotnet run
```

#### Build & Run (Visual Studio)

1. Open `JSONhelper.slnx` in Visual Studio 2022 / 2026 (with the **.NET desktop development** workload).
2. Press **F5** to build and launch **JsonPick**.

#### Publish a Standalone Single-File Executable

A self-contained single-file publish profile (`Properties/PublishProfiles/SingleFile-win-x64.pubxml`) is included—no .NET runtime installation or external dependencies required:

```powershell
dotnet publish -p:PublishProfile=SingleFile-win-x64
```

`JSONhelper.exe`, `jsonpick.cmd`, `data.json`, and `EXAMPLE.md` will be written to `bin\Release\net10.0-windows\publish\win-x64\` (ready to zip for release). You can also publish from Visual Studio via **Build → Publish → SingleFile-win-x64**.

---

## Keyboard Shortcuts

| Shortcut | Action |
|---|---|
| `F1` | Open in-app Help & Use Cases |
| `Ctrl + A` | Select all JSON in the Raw JSON editor |
| `Left` / `Right` | Switch tabs when a pivot bar is focused |
| `Esc` | Close the Help dialog |

---

## Project Structure

```text
├── Program.cs                  # Application entry point (GUI & CLI routing)
├── CliRunner.cs                # Command-line parser, field resolver & headless generator
├── Form1.cs / Form1.Designer.cs# Main JsonPick UI and event wiring
├── HelpForm.cs                 # In-app Help, Use Cases & Tips dialog
├── FluentTheme.cs              # Fluent 2 Light/Dark palettes, typography & DWM chrome
├── FluentControls.cs           # Custom Fluent 2 cards, buttons, pivots, inputs & badges
├── JsonTreeBuilder.cs          # Extractable fields index & wildcard-aware JSON tree builder
├── JqQueryBuilder.cs           # jq path/filter/command builder & local preview evaluator
├── PythonQueryBuilder.cs       # Python expression, script & one-liner generator
├── QueryLanguageBuilders.cs    # JSONPath, JMESPath, SQL & yq generators
├── CodeLanguageBuilders.cs     # PowerShell, JS/TS, C# & Go (gjson) generators
├── jsonpick.cmd                # Synchronous CLI wrapper for PowerShell & CMD
├── data.json                   # Example JSON test payload bundled in releases
└── EXAMPLE.md                  # GUI & CLI quick-test guide bundled in releases
```

---

## Contributing

Contributions, bug reports, and feature suggestions are welcome! Feel free to open an issue or submit a pull request.

## License

This project is free and open source, released under the **MIT License** — see [LICENSE.txt](LICENSE.txt) for details.
