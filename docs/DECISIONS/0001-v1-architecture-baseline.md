# ADR 0001: ShotBinder V1 architecture baseline

- Status: Accepted for V1 planning
- Date: 2026-12-24

## Context

ShotBinder V1 is a lightweight local-first Windows screenshot workflow. It must capture images from Snipping Tool, organize them into projects/sessions, preserve originals, support derived image processing, compare captures, generate PDF/DOCX, and create ZIP handoff packages.

## Decision

- Use C#, .NET 10 LTS, WinUI 3, and a stable Windows App SDK release.
- Use one desktop process and in-process services; do not introduce a local HTTP server or separate worker service.
- Use SQLite through Microsoft.Data.Sqlite and direct repositories/SQL initially.
- Isolate clipboard, Win32, WIC, WebView2, Open XML, and packaging integrations in Infrastructure.
- Keep Core independent of WinUI.
- Preserve original captures and write processed images under Derived/.
- Use event-driven clipboard notifications only during an active capture session.
- Use WebView2 lazily for PDF export, Open XML SDK for DOCX, and System.IO.Compression for ZIP.
- Prefer a small solution; add assemblies only when a real dependency boundary requires it.

## Consequences

The application avoids an embedded browser runtime as its desktop shell, polling loops, and unnecessary background services. Platform-independent logic can be tested separately from Windows desktop integration. The deployment packaging and V1 OCR decision is recorded in ADR 0002.


## Toolchain pin (2026-12-24)

- .NET SDK: 10.0.405 in root `global.json` and CI.
- .NET 10 runtime servicing baseline: 10.0.16 (active LTS).
- Windows App SDK: 2.7.2 Stable; pin this exact package version in the WinUI project.
- Revalidate stable servicing versions before release. Preview and Experimental packages are excluded from production.
- Official references: https://dotnet.microsoft.com/en-us/download/dotnet/10.0, https://dotnet.microsoft.com/en-us/platform/support/policy, https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads/.
