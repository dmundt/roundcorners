# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/2.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.9.2] - 2026-12-09

### Changed

- Show "Round Corners" in the tray icon tooltip.

### Fixed

- Avoid opening Settings when Windows restarts RoundCorners while another instance is already running.

## [0.9.1] - 2026-12-09

### Added

- Start RoundCorners automatically after a fresh interactive MSI installation.
- Show the application version in the settings window title.

## [0.9.0] - 2026-12-09

### Added

- Added Windows ARM64 Native AOT builds and matching MSI and portable ZIP packages.
- Added an MIT license.

### Changed

- Show Windows monitor names alongside display numbers in settings when available.
- Improved settings layout with larger text and controls, clearer spacing, and a more accessible radius label.
- **Breaking:** Renamed the application from RoundScreen to RoundCorners. Uninstall RoundScreen before installing RoundCorners; settings are not migrated.

[Unreleased]: https://github.com/dmundt/roundcorners/compare/v0.9.2...HEAD
[0.9.2]: https://github.com/dmundt/roundcorners/compare/v0.9.1...v0.9.2
[0.9.1]: https://github.com/dmundt/roundcorners/compare/v0.9.0...v0.9.1
[0.9.0]: https://github.com/dmundt/roundcorners/releases/tag/v0.9.0
