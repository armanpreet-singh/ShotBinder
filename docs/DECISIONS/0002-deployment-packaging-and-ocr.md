# ADR 0002: MSIX deployment and V1 OCR scope

- Status: Accepted
- Date: 2026-12-24
- Related task: P0-05

## Context

ShotBinder is a WinUI 3 Windows desktop application. The deployment model must support the chosen Windows APIs without adding avoidable dependencies to the screenshot capture and storage foundation. The handoff identifies package identity as a prerequisite for Windows desktop OCR and directs the project to defer OCR rather than compromise core capture and storage if packaging becomes a blocker.

## Decision

1. Ship V1 as a **packaged WinUI 3 desktop application using single-project MSIX packaging**. Do not add a separate packaging project unless a concrete future requirement needs one.
2. **Windows OCR is not part of the V1 baseline.** Defer the API and product feasibility decision to P6-06. Consider opt-in OCR indexing in P6-07 only if P6-06 passes and the capability is explicitly approved.
3. Keep capture intake, project/session storage, image organization, comparison, compression, PDF/DOCX generation, and ZIP export fully usable without OCR.
4. Keep MSIX signing, certificate ownership, update distribution, and installer release validation for the later release-hardening task P11-14.

## Prototype and verification

A temporary blank WinUI 3 project was generated in packaged mode using Microsoft's WinUI C# template pack. It was not added to the product source tree. The prototype verified a .NET 10 Windows target, Windows App SDK 2.7.2, Windows SDK Build Tools 10.0.26100.9457, the WinApp helper 0.9.0, and a non-empty MSIX manifest identity.

GitHub Actions run [51606792928](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51606792928) restored and built the generated project for `win-x64` with zero warnings and zero errors. This was a compile check only: CI did not install or interactively launch the package. The real `ShotBinder.App` project and local launch check belong to P1-02.

## Consequences

- The app project will include package identity and an MSIX manifest.
- Windows APIs that require package identity remain available for later feasibility work.
- OCR is not a dependency, automatic background process, or release blocker for V1.
- The development machine needs MSIX packaging tools.
- MSIX signing and distribution decisions remain open until release hardening.