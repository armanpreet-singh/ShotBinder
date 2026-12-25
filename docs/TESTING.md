# Testing strategy

## Test layers

- Core unit tests: domain validation, session state transitions, sequencing, path sanitization, and use cases without WinUI dependencies. The project is `tests/ShotBinder.Core.Tests`, targets platform-neutral `net10.0`, and references Core only.
- Infrastructure/storage tests: SQLite repositories, atomic file writes, project reopen, duplicate handling, and recovery behavior.
- Windows integration tests: clipboard notifications, WIC codecs, file/folder pickers, tray behavior, notifications, WebView2, and MSIX behavior.
- End-to-end/manual tests: Snipping Tool capture, 20-capture proof, gallery behavior, and the full release journey.

## Core unit-test project

P1-05 establishes the Core test project with xUnit.net v3 and its VSTest adapter. The project intentionally uses the `xunit.v3.mtp-off` package variant so the repository's pinned .NET 10 SDK continues to use the existing VSTest-based `dotnet test` workflow and TRX reporting. This avoids enabling Microsoft Testing Platform for only one test project while the solution CI and developer commands remain VSTest-based.

Pinned package versions in `ShotBinder.Core.Tests.csproj`:

| Package | Version | Purpose |
|---|---:|---|
| `xunit.v3.mtp-off` | 4.0.4 | xUnit.net v3 test framework with Microsoft Testing Platform support disabled; keeps this project on VSTest |
| `xunit.runner.visualstudio` | 4.0.2 | VSTest adapter for Visual Studio and `dotnet test` |
| `Microsoft.NET.Test.Sdk` | 18.13.0 | .NET test host and SDK integration |

The initial architecture tests assert that Core targets `.NETCoreApp,Version=v10.0` and has no direct references to the App, Infrastructure, WinUI, Windows App SDK, or Windows API assemblies. Behavioral tests will be added alongside the corresponding Core models and use cases; the empty Core assembly does not justify inventing fake domain tests.

Run the suite from the repository root:

~~~powershell
dotnet test ShotBinder.sln --configuration Release --no-build --no-restore --logger "trx;LogFileName=ShotBinder.trx" --results-directory TestResults
~~~

A successful test command is not enough by itself: confirm that TRX output exists and reports discovered tests. An empty or absent TRX file is not unit-test coverage.

## Main window manual smoke test (P1-07)

Run this check on the documented Windows 11 x64 product-test environment after installing/building the packaged app:

1. Launch ShotBinder and confirm that the application window opens with the title "ShotBinder".
2. Confirm the restored client area starts at 1200 × 800 logical pixels.
3. Resize the window wider and taller, then smaller. Confirm it remains resizable and the outer app-window bounds cannot be reduced below 800 × 600 effective pixels. The minimum is enforced by the default OverlappedPresenter and converted to physical pixels using the current XamlRoot rasterization scale.
4. Close the window normally and confirm the application exits without an unhandled exception.
5. Relaunch once to confirm the startup path remains healthy.

Record the Windows build, app build/commit, each result, and any observed issue in the implementation log and resume checkpoint. A successful CI compile does not satisfy this interactive acceptance test. The initial client area is 1200 × 800 effective pixels. It is applied through `AppWindow.ResizeClient` after converting to physical pixels using `XamlRoot.RasterizationScale`. The minimum outer window bounds are 800 × 600 effective pixels, enforced through `OverlappedPresenter.PreferredMinimumWidth` and `PreferredMinimumHeight`, also converted to physical pixels. The DPI-dependent setup runs from the root Frame's `Loaded` event, because `XamlRoot` can be null before the element is attached to the live visual tree. Minimum constraints are recalculated when the XamlRoot rasterization scale changes. Do not add `Window.Width`, `Height`, `MinWidth`, or `MinHeight`: these are experimental Window sizing APIs and are not part of the pinned stable production SDK.

## Primary navigation manual smoke test (P1-08)

Run this check on the documented Windows 11 x64 product-test environment:

1. Launch ShotBinder and confirm Dashboard is selected by default and its landing content is displayed.
2. Select Projects from the left navigation pane. Confirm Projects becomes the selected destination and its landing content replaces Dashboard.
3. Select Settings using the built-in Settings item at the bottom of the navigation pane. Confirm Settings becomes selected and its landing content appears.
4. Switch between all destinations repeatedly. Confirm selection stays synchronized with displayed content and no stale page or duplicate navigation/back-stack behavior appears.
5. Use keyboard navigation to reach and activate Dashboard, Projects, and Settings. Confirm the same destinations load without requiring a mouse.
6. Resize the window, including a compact width, and confirm the navigation pane and destination content remain usable.

These are navigation-shell acceptance checks only. Project creation, capture/session workflows, preferences, and other destination-specific product behavior are not claimed by the placeholder landing pages. Record the Windows build, app build/commit, each result, and any observed issue in docs/IMPLEMENTATION_LOG.md and docs/RESUME_CHECKPOINT.md.

## CI boundaries

GitHub Actions uses a Windows runner. Automated build and test checks run when ShotBinder.sln and test projects are present. Tests requiring an interactive Windows desktop must be identified explicitly and must not be reported as passing when they were skipped.

The workflow publishes a TRX summary to the job summary and retains build/test logs when a job fails. NuGet caching remains disabled until committed package lock files are available.

## Completion evidence

For each task, record the command, environment, pass/fail/skip result, and any manual validation still required in docs/IMPLEMENTATION_LOG.md and docs/RESUME_CHECKPOINT.md.
