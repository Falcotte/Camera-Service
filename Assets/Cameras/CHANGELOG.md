# Changelog

All notable changes to this package are documented here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

## [1.2.0] - 2026-12-28

### Added

- The Camera Inspector shows the active camera and role plus configuration issues in loaded scenes. Editor tools can call CameraSetupValidator.Validate to check camera roles, targets and optional URP bindings without modifying cameras.

## [1.1.0] - 2026-12-28

### Added

- CameraOverlayBinding attaches a UI camera to the registered service’s URP stack across scene loads, service replacements and role changes. Multiple UI cameras and the manual overlay can coexist.

## [1.0.1] - 2026-12-28

### Fixed

- Duplicate automatic hosts leave the active cameras and their role targets untouched.
- Role bindings update before camera change callbacks run.
