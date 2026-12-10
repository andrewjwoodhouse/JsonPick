# JsonPick — Examples & Quick Test Guide

This folder includes everything you need to try **JsonPick** in both GUI and CLI modes:

- `JSONhelper.exe` — Standalone Windows application (Fluent 2 GUI + CLI)
- `jsonpick.cmd` — Synchronous command-line wrapper for PowerShell / CMD
- `data.json` — Example JSON file used in all examples below

---

## 1. Try the GUI

Launch the GUI with `data.json` already loaded using any of these methods:

- **Command line**:
  ```powershell
  .\jsonpick.cmd --gui -i data.json
  ```
- **Drag and drop**: Drag `data.json` directly onto `JSONhelper.exe`.
- **Copy & paste**: Double-click `JSONhelper.exe`, copy the contents of `data.json`, and click **Paste**.

### Things to try in the GUI

1. **Extract all values from an array**: In **Fields (Extract Values)**, click **`name`** (`.name[]`). Notice the preview immediately shows `"Alice"`, `"Bob"`, `"Charlie"`. Toggle **Raw (`-r`)** on the `jq` tab to strip quotes.
2. **Extract a hyphenated field across an array of objects**: Click **`first-name`** (`.users[]["first-name"]`), then switch across the **`jq`**, **`Python`**, **`PowerShell`**, **`JSONPath`**, **`JMESPath`**, **`JS / TS`**, **`C#`**, **`SQL`**, **`Go`**, and **`yq`** tabs.
3. **Multi-field extraction**: Check both **`id`** and **`first-name`**, then change **Multi-field** to **Object / Dict ({k: v})** to see piped object extraction (e.g., `.users[] | {id: .id, "first-name": .["first-name"]}`).
4. **Optional key + Safe mode**: Select **`nickname`** (only present on Bob), switch to **Python**, and toggle **Safe (`.get()`)** to generate `[user.get("nickname") for user in data.get("users", [])]`.
5. **Single index vs. wildcard**: Switch to the **JSON Tree** tab, expand `users` → `[0]` → `email` for `.users[0].email`, then toggle **All array items (`[]`)** to generalize it to `.users[].email`.
6. **Theme & Help**: Click **☾ Dark / ☀ Light** in the top-right to switch themes, or press **`F1`** to open the in-app Help guide.

---

## 2. Try the Command Line (`jsonpick.cmd`)

Open PowerShell or Command Prompt in this directory and run any of the commands below.

### List all extractable fields

```powershell
.\jsonpick.cmd -i data.json --list-fields
```

### Generate `jq` commands

```powershell
# Extract all entries from the "name" array as raw lines
.\jsonpick.cmd -i data.json -f name -t jq -r
# -> jq -r '.name[]' data.json

# Extract a hyphenated field from every user (PowerShell shell escaping)
.\jsonpick.cmd -i data.json -f first-name -t jq -r --shell powershell
# -> jq -r '.users[]["first-name"]' data.json

# Extract multiple fields as JSON objects
.\jsonpick.cmd -i data.json -f id -f first-name --multi object -t jq
# -> jq '.users[] | {id: .id, "first-name": .["first-name"]}' data.json
```

### Generate Python, PowerShell, JS/TS, C#, and Go code

```powershell
# Python (full script with safe .get() access)
.\jsonpick.cmd -i data.json -f nickname -t python --safe

# Python expression only
.\jsonpick.cmd -i data.json -f first-name -t python --mode expr
# -> [user["first-name"] for user in data["users"]]

# PowerShell Select-Object for multiple fields
.\jsonpick.cmd -i data.json -f id -f first-name --multi object -t powershell --mode expr
# -> $data.users | Select-Object id, 'first-name'

# JavaScript / TypeScript nested array flattening
.\jsonpick.cmd -i data.json -f roles -t js --mode expr
# -> data.users.flatMap(user => user.roles)

# C# (System.Text.Json.Nodes) null-safe LINQ expression
.\jsonpick.cmd -i data.json -f first-name -t csharp --safe --mode expr
# -> (root?["users"] as JsonArray ?? []).Select(user => user?["first-name"])

# Go (tidwall/gjson) path
.\jsonpick.cmd -i data.json -f roles -t go --mode expr
# -> users.#.roles|@flatten
```

### Generate Cloud, Kubernetes, SQL, and `yq` queries

```powershell
# AWS CLI JMESPath --query
.\jsonpick.cmd -i data.json -f id -f first-name --multi object -t jmespath --jmespath-target aws

# Kubernetes kubectl -o jsonpath
.\jsonpick.cmd -i data.json -f first-name -t jsonpath --jsonpath-target kubectl

# PostgreSQL jsonb query
.\jsonpick.cmd -i data.json -f first-name -t sql --dialect postgres

# SQL Server OPENJSON query
.\jsonpick.cmd -i data.json -f first-name -t sql --dialect sqlserver

# yq command
.\jsonpick.cmd -i data.json -f first-name -t yq --json-out
```

### Pipe JSON from stdin & preview extracted values

```powershell
# Preview extracted values locally without needing jq installed
.\jsonpick.cmd -i data.json -f name -r --mode preview

# Print expression, full command/code, and preview together
.\jsonpick.cmd -i data.json -f first-name -t python --mode all

# Pipe raw JSON directly from stdin
Get-Content data.json -Raw | .\jsonpick.cmd -f email -r --mode preview
```

Run `.\jsonpick.cmd --help` to see all available flags.

