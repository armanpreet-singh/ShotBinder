# ShotBinder

<p align="center">
  <strong>A lightweight, memory-efficient Windows screenshot manager.</strong><br />
  Capture, organize, compare, compress, and export screenshots into professional PDF, DOCX, and ZIP packages.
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

> **Active development:** ShotBinder is being built on [`feature/v1-development`](https://github.com/armanpreet-singh/ShotBinder/tree/feature/v1-development). This `main` branch is the public project homepage and intended stable release branch. New implementation work is integrated and validated on the development branch before it is promoted here.

## Project status

| Area | Current status |
|---|---|
| V1 milestone | Phase 3: Projects and sessions UI |
| Latest integrated feature | P3-09: Session lifecycle controls ([PR #36](https://github.com/armanpreet-singh/ShotBinder/pull/36)) |
| Next planned task | P3-10: Capture status and counter placeholders |
| Roadmap | 28 of 133 task IDs recorded complete in the [V1 roadmap](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/ROADMAP.md) |
| Release | Pre-release. No public release or installer is published yet. |

The latest P3-09 PR-head Windows validation passed **261 automated tests** (127 Core and 134 Infrastructure), with zero Release build warnings or errors. The post-merge Windows CI workflow also passed on the current integration commit.

- [P3-09 PR-head CI run](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809138933)
- [Post-merge integration CI run](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809521788)
- [Open the active development branch](https://github.com/armanpreet-singh/ShotBinder/tree/feature/v1-development)

Automated CI is not the same as final product acceptance. Several interactive Windows UI checks are still outstanding, and the V1 feature set is not complete.

## What is implemented

The current development branch contains the foundations for the desktop application, including:

- A packaged WinUI 3 desktop application shell with Dashboard, Projects, and Settings navigation.
- Project creation, recent-project listing, project opening, renaming, and safe deletion through the Windows Recycle Bin.
- SQLite-backed project, session, and capture metadata repositories.
- Session creation and lifecycle controls for Ready, Capturing, Paused, and Completed states.
- Transactional validation around project and session updates.
- Windows CI for toolchain checks, formatting, Release builds, and automated tests.

These are implementation milestones, not a claim that every workflow has completed manual acceptance or that the application is ready for general release.

## What is still being built

The V1 roadmap continues beyond the current project and session UI work. Major product areas still to be implemented and validated include:

- Screenshot capture and clipboard-based capture workflows.
- Image processing and organization.
- Screenshot comparison and compression.
- Export workflows for PDF, DOCX, and ZIP.
- Final Windows acceptance, packaging, and release validation.

See the [full V1 roadmap](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/ROADMAP.md) for task-level status. Planned capabilities should not be treated as available features until they are implemented and verified.

## Technology

- **Language:** C#
- **Runtime:** .NET 10
- **Desktop UI:** WinUI 3
- **Metadata storage:** SQLite
- **Target platform:** Windows 11 x64 baseline

## Repository workflow

To keep the public release branch stable while development continues:

1. `main` is the public-facing project page and future V1 release branch.
2. `feature/v1-development` is the active integration branch.
3. Individual tasks are developed on scoped feature branches and merged into the integration branch through pull requests.
4. The integration branch will be proposed for `main` when the V1 release criteria, automated checks, manual Windows acceptance, and packaging checks are satisfied.

This means the code visible on `main` may lag behind active development by design. Follow the [development branch](https://github.com/armanpreet-singh/ShotBinder/tree/feature/v1-development) for the latest implementation.

## Project documentation

The detailed engineering documentation is maintained alongside the implementation on the development branch:

- [V1 roadmap](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/ROADMAP.md)
- [Changelog](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/CHANGELOG.md)
- [Architecture](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/ARCHITECTURE.md)
- [Database schema](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/DATABASE_SCHEMA.md)
- [Windows testing guide](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/TESTING.md)
- [Resume checkpoint](https://github.com/armanpreet-singh/ShotBinder/blob/feature/v1-development/docs/RESUME_CHECKPOINT.md)

---

ShotBinder is under active development. Features, interfaces, and documentation may change as the V1 implementation progresses.
