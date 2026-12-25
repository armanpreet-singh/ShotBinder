# ShotBinder Resume Checkpoint

**Last verified:** 2026-12-25  
**Product:** ShotBinder  
**Repository:** armanpreet-singh/ShotBinder  
**Integration branch:** `feature/v1-development`  
**Current task branch:** `feature/p2-06-project-descriptor`

## Progress snapshot

- **Last completed task IDs:** P0-01 through P0-07, P1-01 through P1-06, and P2-01 through P2-05. P1-07 through P1-10 implementations are merged and automated verification passed; their manual Windows acceptance remains open.
- **Current milestone:** Phase 2 — Build project storage and the domain model (in progress).
- **Current implementation chunk:** P2-06 — Create the project descriptor on `feature/p2-06-project-descriptor`, based on P2-05 merge commit `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4`. Implement the root `project.json` contract and Infrastructure store, deriving RootPath from the containing directory and refusing overwrite. The first CI attempt (#75) stopped at formatting due to xUnit1051 cancellation-token analyzer warnings; test execution was skipped, not failed. The test calls were corrected in commit `26798a85cee3c63c7efc2d7299c72373f529bb1c`; PR-head CI run #76 is in progress.
- **Next incomplete task:** P2-06 — verify formatting, Release build, and TRX results on corrected PR head `26798a85cee3c63c7efc2d7299c72373f529bb1c` (run #76 currently in progress). PR #18 remains draft/open and unmerged. P1-07 through P1-10 manual Windows acceptance remains open.
- **Roadmap progress:** 18 of 133 tasks checked. P1-04 through P1-06 are checked. P1-07 through P1-10 remain unchecked pending manual Windows acceptance; P2-01 through P2-05 are checked. See `ROADMAP.md`.

## Latest commits and pull requests

- **Latest integration baseline:** `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4` — merge commit for P2-05 PR #17. PR-head Windows Actions run [#73](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51752023347) passed formatting, packaged WinUI probe, Release build (0 warnings, 0 errors), 91 Core tests, 6 Infrastructure tests, and TRX summary (97 passed, 0 failed, 0 skipped). Post-merge integration run [#74](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51753014566) also passed formatting, Release build (0 warnings, 0 errors), and 97 tests (91 Core + 6 Infrastructure, 0 failed, 0 skipped).
- **P2-06 PR #18:** [open draft](https://github.com/armanpreet-singh/ShotBinder/pull/18), base `feature/v1-development`, head branch `feature/p2-06-project-descriptor`. Initial run [#75](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51754332367) failed at `dotnet format` because the new Infrastructure tests omitted `TestContext.Current.CancellationToken` at 12 async call sites; Release build and tests were skipped, so no test failures were recorded. Fixed in commit `26798a85cee3c63c7efc2d7299c72373f529bb1c`. Corrected-head run [#76](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51755287338) is in progress. PR #18 is not merged.
- **P1-04 PR #5:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/5) into `feature/v1-development` on 2026-12-24.
- **P1-04 final-head CI:** [run 51629860406](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51629860406) passed for head `51e2697032b76febd5ea2fe99685c3cadf1dbbe0`, including toolchain check, packaged WinUI probe, restore, formatting, Release build, and the then-empty test step.
- **P1-05 task branch:** `feature/p1-05-create-unit-test-project`, created from integration commit `ad9bc7f144f070340e1cce30c64358ff37e9dbdf`; tested code/config head `166b317ac3c3a34011c13d69485906bd7979a644`.
- **P1-05 PR #6:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/6) into `feature/v1-development` at `d287fd490269de2280f592ddf239969d654c90c3` on 2026-12-24. Windows Actions run [51631976419](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51631976419) passed for the tested code/config head.
- **P1-05 documentation PR #7:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/7) at `acb5a18db8fb36661676cd3dbdb7b12a8847c5f6`; Windows Actions run [51632835082](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51632835082) passed.
- **P1-06 PR #8:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/8) into `feature/v1-development` at `8433d0873aa73451b1ebabd5f0b2333cf4f0925b` on 2026-12-25. Integration Windows Actions run [51635751227](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51635751227) passed restore, formatting, Release build, and TRX reporting (2 passed, 0 failed, 0 skipped).
- **P1-07 task branch:** `feature/p1-07-main-window`, created from integration commit `8433d0873aa73451b1ebabd5f0b2333cf4f0925b`.
- **P1-07 implementation commit:** `44e9d076e66832ae60d9e4c64a81e3381e348b5e` — `P1-07: set main window size constraints`.
- **P1-07 PR #9:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/9) into `feature/v1-development` at `faa486c18931bdd5279a667c8c09c27bb45ecb4d`. Corrected head `85993670ee1725bae769c71c7a90cd3dfffa78b5` passed Windows Actions run [51724039263](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51724039263), including Release build (0 warnings, 0 errors) and tests (2 passed, 0 failed, 0 skipped). Manual Windows acceptance remains outstanding.
- **P1-08 task branch:** `feature/p1-08-primary-navigation`, created from merge commit `faa486c18931bdd5279a667c8c09c27bb45ecb4d`; implementation commit `f8a105ceffe2af5865c5d375e1b2803e2875dd6d`.
- **P1-08 PR #10:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/10) into `feature/v1-development` at `a6d53ca291da4f501c0c2a717488647ce50958a1`. PR-head run [51725303540](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51725303540) and post-merge run [51726480733](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51726480733) passed Release build and tests (2 passed, 0 failed, 0 skipped). Manual Dashboard, Projects, Settings, keyboard, and resize acceptance remains outstanding.
- **P1-09 task branch:** `feature/p1-09-diagnostics-logging`, created from P1-08 merge commit `a6d53ca291da4f501c0c2a717488647ce50958a1`; implementation commit `842edf74707cafdb4da2cb42a30cc240a10ef2a2`.
- **P1-09 PR #11:** [merged](https://github.com/armanpreet-singh/ShotBinder/pull/11) into `feature/v1-development` at `c70fbb668e6ea27e8565f0410823e4f3f6890e34`. PR source run #52, documentation run #54, and post-merge integration run #55 passed; run #55 recorded 0 warnings, 0 errors and six passing tests. Manual Windows log-file inspection remains outstanding.
- **P1-10 task branch:** `feature/p1-10-global-exception-boundary`, created from P1-09 merge commit `c70fbb668e6ea27e8565f0410823e4f3f6890e34`; implementation commits `9ec2a458c8b6f1e9ebfd6db10e9a0b0b2ec3bd90` and `6bfbce72c977ced014982d83ee3d0c97a1c165e0`. PR [#12](https://github.com/armanpreet-singh/ShotBinder/pull/12) merged at `94e8832fecf1495110e68fc215698a59c22d149e`. PR-head run #57 and post-merge run #58 passed; both had 0 warnings/errors and 8 tests. Manual Windows exception smoke acceptance remains outstanding.
- **P2-01 task branch:** `feature/p2-01-project-model`, created from P1-10 merge commit `94e8832fecf1495110e68fc215698a59c22d149e`; model/test commit `5dd53d3a4344c0d8a84564cf75cc8648938dadd1`, test assertion fix `f9e7305a0f3f80377d3fb6d5493bd009df518edd`, documentation commits `47b643486c9a5124ebeb56932f0e0cfed9b20eb8`, `bf235fb3e7f531fd6f2d3fc202b571381253b442`, `c2d3e486ffb1b4c6e9adfddd9d6da1e934f85fea`, and `fe3738fd73a8545b57cdf5f04679ccf3c5b6a12b`. PR [#13](https://github.com/armanpreet-singh/ShotBinder/pull/13) merged at `f68965cee7f34ff1c4b53671ca56eda0ca167938`; PR-head run #62 passed 20 tests with no warnings/errors. Post-merge run #63 passed with 20 tests (14 Core + 6 Infrastructure), 0 warnings, and 0 errors.
- **P2-02 task branch:** `feature/p2-02-session-model`, created from P2-01 merge commit `f68965cee7f34ff1c4b53671ca56eda0ca167938`; source commit `9a03c9e4d357916bc6cf60111bce4bf25e278b8d`. PR [#14](https://github.com/armanpreet-singh/ShotBinder/pull/14) merged at `f642ac7f6a01ab43a7d05b06ddd6e8599d307846`. PR-head run #65 passed formatting, Release build, and 33 tests (27 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run #66 passed formatting, Release build, and all 33 tests (27 Core + 6 Infrastructure, 0 failed, 0 skipped).
- **P2-03 task branch:** `feature/p2-03-capture-item-model`, created from P2-02 merge commit `f642ac7f6a01ab43a7d05b06ddd6e8599d307846`. PR [#15](https://github.com/armanpreet-singh/ShotBinder/pull/15) merged at `2db1b12c51ec56185fee2cde51e6b3d91f47a30d`. PR-head run #68 passed formatting, Release build, and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run #69 passed formatting, Release build, and all 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped).
- **P2-04 task branch:** `feature/p2-04-project-folder-layout`, created from P2-03 merge commit `2db1b12c51ec56185fee2cde51e6b3d91f47a30d`. PR [#16](https://github.com/armanpreet-singh/ShotBinder/pull/16) merged at `6d18bf32ee0baf709ff3c960288b671e2740575d`; PR-head Windows Actions run #72 passed formatting, Release build (0 warnings, 0 errors), and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). No post-merge run was found.
- **P2-05 task branch:** `feature/p2-05-name-sanitization`, created from P2-04 merge commit `6d18bf32ee0baf709ff3c960288b671e2740575d`. PR [#17](https://github.com/armanpreet-singh/ShotBinder/pull/17) merged at `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4`; PR-head Windows run #73 passed with 0 warnings, 0 errors and 97 tests. Post-merge run #74 also passed formatting, Release build (0 warnings, 0 errors), and 97 tests (91 Core + 6 Infrastructure, 0 failed, 0 skipped).
- **P2-06 task branch:** `feature/p2-06-project-descriptor`, created from P2-05 merge commit `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4`; descriptor contract/store, tests, and docs are being implemented.
- **main:** remains at initial commit `7f0b6c7b9c0161224dc7948ad8aa3eac500ac914`. Do not update it during implementation.


## P2-06 implementation

- Add `ShotBinder.Infrastructure.Projects.ProjectDescriptorStore` to write/read root `project.json`.
- Persist Id, Name, CreatedUtc, and SchemaVersion only; derive RootPath from the directory used to load the descriptor.
- Create the project root when needed, refuse to overwrite an existing descriptor, and validate metadata through the Core Project constructor.
- Atomic writing stays with P2-13. This task creates no remaining project folders or SQLite database.
- Add Windows Infrastructure tests for JSON contract, round-trip, no-overwrite, malformed/incomplete JSON, and invalid metadata. CI is pending.

## P1-07 implementation

- Preserved the ShotBinder title, Mica backdrop, custom title bar, and root content frame.
- Initial client size: 1200 × 800 effective pixels, set through `AppWindow.ResizeClient` after conversion using `XamlRoot.RasterizationScale`.
- Minimum outer window bounds: 800 × 600 effective pixels, enforced using `OverlappedPresenter.PreferredMinimumWidth` and `PreferredMinimumHeight`, converted to physical pixels. DPI-dependent setup runs from `RootFrame.Loaded` so `XamlRoot` is attached before reading `RasterizationScale`; minimum constraints are recalculated when the scale changes.
- Removed the unsupported `Window.Width`, `Height`, `MinWidth`, and `MinHeight` attributes. Current Microsoft Learn documentation identifies these Window sizing properties as experimental; the pinned production SDK is stable Windows App SDK 2.7.2.
- No new packages or native interop were added.
- First implementation commit `44e9d076e66832ae60d9e4c64a81e3381e348b5e` is retained as history; the stable-API correction merged in PR #9 at `faa486c18931bdd5279a667c8c09c27bb45ecb4d`.
- Corrected PR-head run #45 and post-merge integration run #46 both passed the Release build and tests (2 passed, 0 failed, 0 skipped). P1-07 remains unchecked pending manual acceptance: launch, verify title and client size, resize both directions, verify minimum outer bounds, close normally, and relaunch.

## P1-08 implementation

- Added a left-pane WinUI `NavigationView` to `MainPage` with Dashboard and Projects destinations and the built-in Settings destination.
- Added `NavigationPlaceholderPage` to display distinct heading/description content for each destination. Destination-specific product workflows remain assigned to later tasks.
- Routed selection to the main content Frame and cleared its back stack because this shell does not expose page-level back navigation.
- PR #10 merged into `feature/v1-development` at `a6d53ca291da4f501c0c2a717488647ce50958a1`.
- PR-head Windows Actions run #47 (51725303540) and post-merge run #51 (51726480733) passed Release build (0 warnings, 0 errors), tests (2 passed, 0 failed, 0 skipped), and TRX summary.
- Manual Windows selection, Settings, keyboard, and resize acceptance remains outstanding; P1-08 remains unchecked.

## P1-09 implementation

- Added `ShotBinderFileLoggerProvider` in Infrastructure and referenced `Microsoft.Extensions.Logging.Abstractions` 10.0.16. App references Infrastructure and `Microsoft.Extensions.Logging` 10.0.16.
- Configured an Information-level logger factory in the App composition root.
- Current log events cover application initialization, launch, main-window activation/close, and primary navigation changes.
- Files are written under Local Application Data / `ShotBinder/Logs`, named by UTC date, with seven-day retention, a 1 MiB per-file limit, and a maximum of three files per UTC day. File I/O is synchronized; logging failures fall back to Debug output and do not fail the application.
- Added `tests/ShotBinder.Infrastructure.Tests` for formatted entries/exceptions, rotation and daily caps, concurrent writes, and expired-file cleanup. Added the project to `ShotBinder.sln`.
- Current call sites do not log screenshot/clipboard payloads or project content. Keep that privacy rule for future call sites.
- PR #11 is merged at `c70fbb668e6ea27e8565f0410823e4f3f6890e34`. Source run #52, docs-only run #54, and post-merge run #55 passed. Run #55 passed Release build (0 warnings, 0 errors) and all six tests across Core and Infrastructure (6 passed, 0 failed, 0 skipped). No local Windows build/test or interactive log-file inspection is claimed.


## P1-10 implementation

- Registered the WinUI/XAML application unhandled-exception event, AppDomain unhandled-exception event, and TaskScheduler unobserved-task event before loading application XAML.
- Log unhandled WinUI/AppDomain exceptions at Critical and unobserved task exceptions at Error using the existing local logger.
- Leave WinUI exceptions unhandled and do not call `SetObserved`; preserve the framework/runtime's configured failure behavior.
- Added `ExceptionDiagnosticFormatter` to include exception type names and stack trace while excluding exception messages and `Exception.Data` values.
- Added two Windows Infrastructure tests for nested/aggregate type formatting and privacy omissions.
- Logger-factory disposal now occurs on process exit rather than window close, so close and last-chance exception diagnostics retain the file provider.
- Branch head `6bfbce72c977ced014982d83ee3d0c97a1c165e0`. CI and manual Windows exception smoke checks remain pending; no local Windows validation is claimed.


## P2-01 implementation

- Added the platform-independent `ShotBinder.Core.Projects.Project` entity.
- Metadata: non-empty Guid Id, nonblank Name, zero-offset UTC CreatedUtc, nonblank RootPath, and positive SchemaVersion.
- Properties are read-only; the constructor preserves supplied Name/RootPath without sanitizing or normalizing.
- Added Core tests for construction, metadata preservation, and invalid invariants.
- No filesystem, SQLite, descriptor, or Infrastructure behavior is included in P2-01.
- CI and PR are pending; no local build/test is claimed.


## P2-02 implementation

- Added immutable `ShotBinder.Core.Sessions.Session` with Id, ProjectId, Name, State, StartedUtc, nullable EndedUtc, and SortOrder.
- Added `SessionState` enum values Ready, Capturing, Paused, and Completed. The enum is a persisted vocabulary only; allowed transitions are reserved for P3-08.
- Added validation for non-empty IDs, nonblank Name, defined enum values, zero-offset UTC timestamps, end timestamp ordering, and non-negative SortOrder.
- Added Core tests for metadata, open sessions, name preservation, invalid IDs/names/states/timestamps, and sort order.
- PR #14 merged at `f642ac7f6a01ab43a7d05b06ddd6e8599d307846`. PR-head Windows Actions run #65 passed formatting and Release build (0 warnings, 0 errors), with 27 Core tests and 6 Infrastructure tests (33 passed, 0 failed, 0 skipped). Post-merge integration run #66 passed formatting, Release build, and all 33 tests (27 Core + 6 Infrastructure, 0 failed, 0 skipped).
- No local build or test run is claimed. P2-02 does not require a manual UI acceptance test.

## P2-03 implementation

- Added immutable `ShotBinder.Core.Captures.CaptureItem` with Id, SessionId, Sequence, CapturedUtc, CaptureMethod, RelativePath, ThumbnailPath, Width, Height, ByteSize, MimeType, Hash, and optional SourceAppName.
- Validate non-empty IDs, positive one-based Sequence, zero-offset UTC CapturedUtc, nonblank required metadata strings, positive Width/Height/ByteSize, and nonblank SourceAppName when supplied.
- Preserve metadata strings exactly. CaptureMethod remains an opaque string; Hash remains opaque until P6-02 defines the fingerprint algorithm/encoding.
- No path normalization/existence checks, image decoding, fingerprint calculation, persistence, or Infrastructure dependency is introduced.
- Core unit tests cover valid metadata, optional source application metadata, preservation, and invalid input.
- PR #15 merged at `2db1b12c51ec56185fee2cde51e6b3d91f47a30d`. PR-head Windows Actions run #68 passed formatting and Release build (0 warnings, 0 errors), with 58 Core tests and 6 Infrastructure tests (64 passed, 0 failed, 0 skipped). Post-merge integration run #69 was running when this checkpoint was prepared.

## P2-04 implementation

- Added `docs/PROJECT_FOLDER_LAYOUT.md` defining the canonical project root, descriptor/database locations, staging, original/thumbnail/derived/comparison/export/trash folders, canonical relative-path patterns, and archive exclusions.
- Use `Project.RootPath` as the selected root; keep session records in SQLite, not a separate Sessions directory. Internal path components use stable GUIDs instead of mutable display names.
- Place staging under `.shotbinder/staging/` so pending files and final outputs remain on the same volume. Do not expose staging files as committed assets.
- Store path fields as project-relative forward-slash paths; Infrastructure must validate containment and reject traversal at filesystem boundaries.
- PR [#16](https://github.com/armanpreet-singh/ShotBinder/pull/16) merged at `6d18bf32ee0baf709ff3c960288b671e2740575d`.
- PR-head Windows Actions run [#72](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51749441680) passed formatting, Release build (0 warnings, 0 errors), and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). No separate post-merge run was found.

## P2-05 implementation

- Added `ShotBinder.Core.Files.FileNameSanitizer` to turn a proposed display-derived name into one safe Windows filename component.
- Replaces Windows-invalid characters and U+0000–U+001F controls with underscores, trims leading ASCII spaces and trailing spaces/periods, and returns `Untitled` for null/blank/dot-only results.
- Prefixes reserved DOS device names, including superscript COM/LPT forms and names with extensions.
- Preserves valid Unicode and leading dots. Treats path-like input as one leaf name instead of parsing it as a path.
- Does not mutate Project/Session display names or RootPath, guarantee uniqueness, create files, enforce path containment, or guarantee full-path length compliance.
- Tests are in `tests/ShotBinder.Core.Tests/FileNameSanitizerTests.cs`; task CI and PR are pending.

## P1-06 implementation

- Added root `Directory.Build.props` with `Nullable=enable` so all SDK-style projects inherit nullable reference types.
- Removed the repeated nullable setting from App, Core, Infrastructure, and Core.Tests project files.
- Retained project-specific target frameworks, implicit usings, and package settings.
- Windows Actions run 51634451551 passed restore, formatting, Release build, and both existing Core tests (2 passed, 0 failed, 0 skipped). No local build is claimed.

## P1-04 implementation

- Added `src/ShotBinder.Infrastructure/ShotBinder.Infrastructure.csproj` as an SDK-style C# class library targeting `net10.0-windows10.0.26100.0`.
- Set `TargetPlatformMinVersion` to `10.0.17763.0`, matching the minimum platform version declared by the App project.
- Nullable reference types and implicit usings are enabled.
- Root namespace and assembly name are `ShotBinder.Infrastructure`.
- Added a project reference from Infrastructure to `ShotBinder.Core`; Core does not reference Infrastructure.
- Added Infrastructure to `ShotBinder.sln` with Debug and Release / Any CPU configurations.
- No NuGet package references have been added. WinUI and Windows App SDK remain confined to the App project.
- Concrete Windows adapters are not implemented by this project-creation task; add the required packages/APIs in the later adapter tasks.

## Build and test status

- **P1-04:** Complete. PR #5 merged at `ad9bc7f144f070340e1cce30c64358ff37e9dbdf`; Windows Actions run 51629860406 passed restore, formatting, and Release build.
- **P1-03 CI:** GitHub Actions run [51628500132](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51628500132) passed toolchain verification, collector syntax validation, packaged WinUI probe, solution restore, formatting verification, and Release build for commit `64461fbff3c5cfd815d15a4c099febba7bf5d906`. Core and App assemblies were produced with 0 warnings and 0 errors.
- **P1-03 final-head CI:** Run [51629082188](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51629082188) passed for the documentation-updated PR #4 head.
- **P1-05:** Complete and merged. CI run 51631191425 exposed the xUnit MTP v2/VSTest mismatch. The project switched to `xunit.v3.mtp-off`, retained the VSTest adapter, and made missing/empty TRX output fail CI. Run 51631976419 passed with **2 passed, 0 failed, 0 skipped**, including TRX summary validation. No local build or test run is claimed.
- **P1-06:** Complete and merged via PR #8 at `8433d0873aa73451b1ebabd5f0b2333cf4f0925b`. Integration Windows Actions run 51635751227 passed restore, formatting, Release build, and TRX reporting with 2 passed, 0 failed, 0 skipped.
- **P1-07:** PR #9 is merged. Corrected run [51724039263](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51724039263) and post-merge integration run [51724834276](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51724834276) passed toolchain checks, packaged probe, restore, formatting, Release build (0 warnings, 0 errors), tests (2 passed, 0 failed, 0 skipped), and TRX summary. Manual Windows launch/resize/minimum-size/close/relaunch acceptance remains outstanding.
- **P1-08:** PR #10 merged at `a6d53ca291da4f501c0c2a717488647ce50958a1`. PR-head run [51725303540](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51725303540) and post-merge run [51726480733](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51726480733) passed Release build and tests (2 passed, 0 failed, 0 skipped). Manual Dashboard, Projects, Settings, keyboard, and resize acceptance remains outstanding.
- **P1-09:** PR #11 merged at `c70fbb668e6ea27e8565f0410823e4f3f6890e34`. Source run #52, docs-only run #54, and post-merge run #55 passed; run #55 passed Release build (0 warnings, 0 errors) and six tests (0 failed, 0 skipped). Manual Windows log-file acceptance remains outstanding.
- **P1-10:** PR #12 merged at `94e8832fecf1495110e68fc215698a59c22d149e`. PR-head run #57 and post-merge run #58 passed Release build (0 warnings, 0 errors) and 8 tests (2 Core + 6 Infrastructure). Manual Windows exception smoke acceptance remains outstanding.
- **P2-01:** PR #13 merged at `f68965cee7f34ff1c4b53671ca56eda0ca167938`. PR-head Windows Actions run #62 passed formatting, Release build (0 warnings, 0 errors), Core tests (14 passed), Infrastructure tests (6 passed), and TRX summary (20 passed, 0 failed, 0 skipped). Post-merge run #63 passed with 20 tests (14 Core + 6 Infrastructure), 0 warnings, and 0 errors.
- **App launch/package:** CI builds the app assembly but does not install the MSIX or interactively launch it. Local Windows installation/launch evidence remains outstanding.
- **Local development toolchain:** No local development-toolchain verifier run is recorded. CI evidence does not prove the user's personal Windows toolchain state.

## Environment status

- **Physical system:** One x64 PC with Windows 10 Enterprise 22H2 and Windows 11 Home Single Language installed in a dual-boot configuration.
- **Windows 11 product-test baseline:** Home Single Language (CoreSingleLanguage), 25H2, build 26200.8037, AMD64; AMD Ryzen 3 5425U with Radeon Graphics; 4 physical / 8 logical cores; 15.4 GiB RAM as rounded by the collector; C: 335 GiB total / 221.9 GiB free. Inventory captured 2026-12-25 03:32:41 +05:30, as reported by the test PC.
- **Windows 10 historical snapshot:** Enterprise 22H2, build 19045.6456; C: 131.27 GiB total / 13.59 GiB free. These values apply only to the Windows 10 system volume at capture time.
- **P0-07 — Complete:** Windows 11 edition, version/build, x64 architecture, hardware profile, and active system-volume capacity/free space are recorded in `docs/test-environment.md`.
- **Deferred UI checks:** Display resolution, scaling, DPI, and multi-monitor behavior remain assigned to P11-12.

## Outstanding issues

1. Complete and record the P1-07 Windows desktop launch, initial client-size, minimum-size, resize, close, and relaunch smoke test. Keep P1-07 unchecked until it passes.
2. Complete P1-08 manual Dashboard, Projects, Settings, keyboard, and resize smoke tests. Its PR-head and post-merge Windows CI are green.
3. Complete P1-09 manual Windows launch/log-file acceptance; PR source CI, docs CI, and post-merge integration CI are green.
4. Complete P1-10's disposable Windows exception smoke test, checking local Critical/Error diagnostics, privacy omissions, and preserved default exception behavior.
5. Complete P2-06 project descriptor implementation and verify its Windows CI.
6. Run `scripts/Verify-DevelopmentEnvironment.ps1`
7. Validate a local Windows 11 Release build
8. The exact minimum supported Windows 11 build
9. CI dependency caching
10. MSIX signing

## Implementation decisions to preserve

- Canonical product, solution, application, namespace, and executable naming: `ShotBinder`, `ShotBinder.sln`, `ShotBinder.App`, `ShotBinder.*`, and `ShotBinder.exe`.
- All implementation changes go through short-lived task branches and PRs targeting `feature/v1-development`. Never commit directly to the integration branch or the default branch. Do not merge without explicit user authorization.
- .NET SDK pin: `10.0.405` in root `global.json`; .NET 10 runtime servicing baseline: `10.0.16` (LTS).
- Technology stack decision: retain C#/.NET 10 and WinUI 3 for V1; Rust is a benchmark-gated option for a narrowly scoped native library only. See `docs/DECISIONS/0003-technology-stack.md`.
- Windows App SDK baseline: `2.7.2` Stable. Recheck stable servicing versions before release; do not use Preview or Experimental packages in production.
- Windows 11 Home Single Language x64 is the official V1 product-test baseline on the dual-boot PC.
- Core targets platform-neutral `net10.0`; it must not reference WinUI, Windows App SDK, Infrastructure, or Windows-specific APIs.
- Infrastructure targets `net10.0-windows10.0.26100.0` and may reference Core. Core must never reference Infrastructure.
- Infrastructure owns Windows-specific adapters and implementations of Core interfaces. App is the composition root and may consume Infrastructure, but Windows platform adapters do not belong in App.
- Add platform-specific NuGet packages only when a concrete adapter task requires them. Do not add EF Core; V1 uses Microsoft.Data.Sqlite with direct SQL/repositories.
- Deployment: packaged WinUI 3 desktop app with single-project MSIX. See `docs/DECISIONS/0002-deployment-packaging-and-ocr.md`.
- Package identity `ShotBinder.App` / `CN=ShotBinder Development` is provisional and must be replaced/validated for release signing.
- OCR is excluded from the V1 baseline and deferred to P6-06 feasibility. P6-07 is conditional on a passing spike and explicit approval. Core capture/storage/export must not depend on OCR.
- Keep V1 local-first and single-process. Clipboard capture is event-driven and active only while a session is Capturing. Do not register or override `Win+Shift+S`, enumerate Clipboard History, or collect clipboard content while capture is inactive.
- Preserve original captures. Processed images are written under `Derived/`; use bounded queues/caches and lazy full-resolution loading.
- Use SQLite metadata and file-based images, WebView2 lazily for PDF, Open XML SDK for DOCX, and `System.IO.Compression` for ZIP.

## Resume procedure

1. Read this file first.
2. Verify integration branch head, current task branch, roadmap, implementation log, source tree, PR state, and latest Actions run.
3. P1-04 through P1-06 are complete and merged. P1-07 through P1-10 implementations are merged with automated checks recorded; manual Windows acceptance remains open. P1-10 PR #12 merged at `94e8832fecf1495110e68fc215698a59c22d149e`; PR-head run #57 and post-merge run #58 passed eight tests each. P2-01 PR #13 is merged at `f68965cee7f34ff1c4b53671ca56eda0ca167938`; PR-head run #62 and post-merge run #63 passed 20 tests. P2-02 PR #14 is merged at `f642ac7f6a01ab43a7d05b06ddd6e8599d307846`; PR-head run #65 and post-merge run #66 passed 33 tests. P2-03 PR #15 is merged at `2db1b12c51ec56185fee2cde51e6b3d91f47a30d`; PR-head run #68 and post-merge run #69 passed 64 tests. P2-04 PR #16 is merged at `6d18bf32ee0baf709ff3c960288b671e2740575d`; PR-head run #72 passed formatting, Release build (0 warnings, 0 errors), and 64 tests; no separate post-merge run was found. P2-05 PR #17 is merged at `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4`; PR-head run #73 passed Release build (0 warnings, 0 errors) and 97 tests, and post-merge run #74 also passed all 97 tests with 0 warnings and 0 errors. P2-06 is active on `feature/p2-06-project-descriptor`.
4. P2-06 PR #18 remains open and unmerged. Verify corrected-head run #76 before proceeding. Submit all repository changes through PRs targeting `feature/v1-development`; do not commit directly to the integration branch or `main`, and do not merge without explicit user authorization.
5. After every implementation chunk, synchronize `ROADMAP.md`, `CHANGELOG.md`, relevant technical documentation, `docs/IMPLEMENTATION_LOG.md`, and this checkpoint.

## P0-02 verification details

- Verifier: `scripts/Verify-DevelopmentEnvironment.ps1`.
- CI run: [51604470102](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51604470102), success.
- Runner: Windows Server 2025, OS build 10.0.26100.
- .NET SDK: 10.0.405; runtime: 10.0.16.
- Visual Studio: 18.13.12503.80 with `Microsoft.VisualStudio.Workload.ManagedDesktop` and `Microsoft.VisualStudio.Workload.Universal`.
- Windows SDK: 10.0.26100.0.

## P0-05 verification details

- Decision record: `docs/DECISIONS/0002-deployment-packaging-and-ocr.md`.
- Prototype verifier: `scripts/Verify-PackagedWinUIPrototype.ps1`.
- CI run: [51606792928](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51606792928), success.
- Generated target framework: `net10.0-windows10.0.26100.0`.
- Windows App SDK: 2.7.2.
- Windows SDK Build Tools: 10.0.26100.9457.
- WinApp helper: 0.9.0.
- The temporary app was built, not installed or launched.
