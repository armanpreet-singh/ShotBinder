# ShotBinder

<p align="center">
  <strong>A lightweight, local-first Windows screenshot manager.</strong><br />
  Capture, organize, inspect, compare, process, and deliver screenshots from named projects and sessions.
</p>

<p align="center">
  <a href="https://github.com/armanpreet-singh/ShotBinder/actions/workflows/ci.yml">
    <img src="https://github.com/armanpreet-singh/ShotBinder/actions/workflows/ci.yml/badge.svg?branch=feature/v1-development" alt="Windows CI on feature/v1-development" />
  </a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/UI-WinUI%203-0078D4" alt="WinUI 3" />
  <img src="https://img.shields.io/badge/Platform-Windows%2011-0078D4?logo=windows&logoColor=white" alt="Windows 11" />
  <img src="https://img.shields.io/badge/Status-Pre--release-orange" alt="Pre-release" />
</p>

ShotBinder is a local-first Windows desktop application for collecting screenshots into named projects and sessions. Project data stays on the user's device. Original captures are preserved, derived images are kept separate, and unnecessary background work and image decoding are avoided.

## Project status

| Area | Current status |
|---|---|
| V1 milestone | Phase 5 gallery and image management complete |
| Latest integrated feature | P5-13 gallery search and sorting, with P5-08 drag/drop reorder accepted |
| Roadmap | 51 of 133 task IDs marked complete |
| Test package | Windows x64 MSIX 0.1.16.0 |
| Release | Pre-release. V1 is not feature-complete and no signed public installer is published. |

The user-confirmed Windows acceptance for P4-15 and P5-04 through P5-13 is complete on the 0.1.16.0 test package. Earlier application-shell and project-screen manual checks, later V1 phases, and final release hardening remain tracked in the roadmap.

Latest integration validation:
- [Windows CI on the integration branch](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52454919805)
- [Windows MSIX packaging run](https://github.com/armanpreet-singh/ShotBinder/actions/runs/52454919804)
- [Gallery integration PR #92](https://github.com/armanpreet-singh/ShotBinder/pull/92)

The unsigned MSIX is a development acceptance package, not a signed public release installer.

## What is implemented

The current integration branch includes:

- A packaged WinUI 3 desktop app with Dashboard, Projects, Settings, and project/session navigation.
- Project creation, listing, opening, existing-folder recovery, renaming, and safe deletion.
- SQLite-backed project, session, and capture metadata with versioned schema migrations.
- Windows Snipping Tool and clipboard-based screenshot capture, image import, duplicate suppression, notifications, hotkeys, tray controls, Pause/Resume, and Undo.
- A virtualized screenshot gallery with disk-backed thumbnails, mouse and keyboard selection, multi-selection, and same-session drag/drop reorder.
- Capture rename, recoverable project trash, image metadata details, and an on-demand full-resolution viewer.
- Session-scoped gallery search and display-only sorting that does not change the persisted capture order.
- Automated Core and Windows Infrastructure tests, plus Windows CI and MSIX packaging workflows.

## What is still being built

The V1 roadmap continues beyond the gallery milestone. Remaining major product areas include:

- Screenshot intelligence: image metadata, exact duplicate handling, source-app metadata, and an OCR feasibility decision.
- Image resizing and compression.
- Side-by-side and overlay screenshot comparison.
- PDF and DOCX generation.
- Selected-asset ZIP handoff.
- Recovery, performance, privacy, installer, and end-to-end release hardening.

See the [V1 roadmap](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/ROADMAP.md) for task-level status. Planned capabilities should not be treated as available until implemented and verified.

## Technology

- **Language:** C#
- **Runtime:** .NET 10 LTS
- **Desktop UI:** WinUI 3 and Windows App SDK
- **Metadata storage:** SQLite
- **Image operations:** Windows Imaging Component
- **Target platform:** Windows 11 x64

## Repository workflow

- `main` is the public-facing project page and intended stable release branch.
- `feature/v1-development` is the active integration branch.
- Individual tasks are developed on scoped feature branches and merged into the integration branch through pull requests.
- The integration branch is promoted to `main` after its changes, automated checks, manual Windows acceptance, and packaging are reviewed.

Follow the [development branch](https://github.com/armanpreet-singh/ShotBinder/tree/feature/v1-development) for the latest implementation.

## Project documentation

Detailed engineering documentation is maintained alongside the implementation:

- [V1 roadmap](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/ROADMAP.md)
- [Changelog](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/CHANGELOG.md)
- [Architecture](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/ARCHITECTURE.md)
- [Database schema](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/DATABASE_SCHEMA.md)
- [Development setup](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/DEVELOPMENT_SETUP.md)
- [Windows testing guide](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/TESTING.md)
- [Resume checkpoint](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/RESUME_CHECKPOINT.md)

---

ShotBinder is under active development. Interfaces and capabilities may change as V1 progresses.
