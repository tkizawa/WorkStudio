---
name: markdownlint
description: Edit and lint Markdown according to the project rules and markdownlint v0.42.2 rules
---

# Markdownlint

Use this skill when creating or editing Markdown files, or when a Markdown
document does not pass markdownlint validation.

Apply the project standards in `GEMINI.md` before other preferences.
For Markdown formatting, follow the markdownlint v0.42.2 documentation:

<https://github.com/DavidAnson/markdownlint/tree/v0.42.2/doc>

## Workflow

1. Preserve the document's meaning and existing structure.
2. Apply the smallest Markdown formatting changes needed for the rules.
3. Keep headings in a valid, incremental hierarchy.
4. Separate block elements with blank lines where required.
5. Validate the file with the same markdownlint version.

## Validation

Run this command from the repository root:

```powershell
npx --yes markdownlint-cli2 "path\to\file.md"
```

For a directory or the repository:

```powershell
npx --yes markdownlint-cli2 "**/*.md"
```

Do not report success unless markdownlint returns `0 issues`.
