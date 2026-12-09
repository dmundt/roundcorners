# Agent guidance

## Changelog

Maintain the root `CHANGELOG.md` using [Keep a Changelog 2.0](https://keepachangelog.com/en/2.0.0/).

- Record notable, user-facing changes under `## [Unreleased]`; write plainly from the user's perspective.
- Group entries under the standard `Added`, `Changed`, `Deprecated`, `Removed`, `Fixed`, and `Security` headings. Include only headings that have entries.
- Mark breaking changes with `**Breaking:**` in the relevant entry, and state what changes for users and any required upgrade step.
- Exclude internal refactors, tests, build or CI changes, routine dependency updates, and documentation-only edits unless they cause a notable user-facing change.
- Curate and consolidate related changes; do not copy commit messages or list commits.
- Keep newest versions first. For releases, use Semantic Versioning and `YYYY-MM-DD` dates; link version headings to tags or comparisons and keep `[Unreleased]` linked to the latest tag through `HEAD`. If no release tag exists, link `[Unreleased]` to the default branch's commit history.
- When preparing a release, move unreleased entries into the dated version section, add a fresh `Unreleased` section, and omit empty change-type headings.

## Release

- Choose the next `MAJOR.MINOR.PATCH` version using Semantic Versioning; account for breaking changes.
- Update the default version in `Directory.Build.props`, `build.ps1`, and the manual release workflow input.
- Prepare `CHANGELOG.md` as described above. Link the first release to its tag; link later releases to the comparison with the previous tag.
- Run the release build and tests, and confirm CI passes. Resolve failures before tagging.
- Commit the release changes, then create and push an annotated `vMAJOR.MINOR.PATCH` tag on that commit. Do not move or reuse published tags.
- Confirm the tag-triggered release workflow succeeds and the GitHub release contains x64 and ARM64 MSI and ZIP packages plus `SHA256SUMS.txt`. Manual workflow runs produce artifacts only.
