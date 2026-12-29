# ADR 0003: retain the C#/.NET and WinUI 3 application stack

- Status: Accepted for V1
- Date: 2026-12-25
- Related scope: architecture review before P2-05

## Context

ShotBinder V1 is a local-first, single-process Windows desktop screenshot manager. Its primary integration surface is Windows: WinUI views, clipboard notifications, window/application lifecycle, WIC imaging, SQLite, WebView2 PDF output, Open XML DOCX generation, and MSIX packaging. The project already separates the platform-independent ShotBinder.Core from Windows-targeted ShotBinder.Infrastructure and the WinUI application.

Rust was considered as an alternative primary implementation language because of its performance, memory-safety, and native-code advantages.

## Decision

1. Retain **C# and .NET 10 LTS** for application orchestration, domain models, use cases, and services.
2. Retain **WinUI 3 with the stable Windows App SDK** for the native Windows desktop UI and packaged MSIX deployment.
3. Keep Core platform-independent (net10.0) and keep Windows API, filesystem, imaging, SQLite, document, and packaging adapters in Infrastructure.
4. Do not rewrite the application or its domain/storage layers in Rust for V1.
5. Consider a small Rust native library only if later profiling and benchmark tasks identify a specific CPU-bound component where a Rust implementation delivers a material, repeatable improvement on the supported Windows test hardware. Any such library must have a narrow, versioned C ABI, be called behind an Infrastructure interface, and include an explicit deployment, diagnostics, test, and fallback plan. It must not replace WinUI, application orchestration, or the domain model by default.

## Rationale

- The target product is Windows-only for V1, and WinUI 3 is the selected native UI framework. Microsoft documents WinUI 3 desktop development with C# and C++; it recommends C#/.NET for most Windows applications. Rust provides Windows API bindings through windows-rs, but that is not the same as first-class WinUI 3/XAML application project support.
- The current product work is predominantly Windows integration, filesystem and database operations, image codec orchestration, and document/package generation. No end-to-end measurements currently demonstrate that managed execution is a bottleneck.
- A Rust rewrite would add a second toolchain and interop boundary while leaving the Windows UI and packaging requirements unresolved. It would increase build, test, deployment, diagnostics, and contributor complexity without a demonstrated V1 benefit.
- .NET 10 is an active LTS release. Its support policy and the stable Windows App SDK release provide a supported, maintainable baseline for the planned V1 lifecycle.

## Revisit criteria

Revisit this decision only when P11 performance instrumentation and workload benchmarks identify a measured hotspot that is material to a V1 acceptance target, and a prototype comparison demonstrates a measurable benefit after accounting for native interop and deployment costs. A language rewrite based only on theoretical speed or preference is not sufficient.

## References

- Microsoft Windows developer FAQ: https://learn.microsoft.com/en-us/windows/apps/get-started/windows-developer-faq
- WinUI 3 overview: https://learn.microsoft.com/en-us/windows/apps/winui/winui3/
- .NET support policy: https://dotnet.microsoft.com/en-us/platform/support/policy
- Windows App SDK stable channel: https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/stable-channel
- Microsoft-maintained Rust Windows bindings: https://github.com/microsoft/windows-rs
