# ShotBinder V1 Roadmap

This is the repository's authoritative implementation tracker. It contains all 133 task IDs from the approved V1 development handoff. Task IDs and scope are retained; product references use the approved ShotBinder name.

**Current milestone:** Phase 4 — Integrate Windows screenshot capture (in progress)  
**Branch:** feature/v1-development  
**Current task branch:** `feature/v1-development`  
**Completed:** 37 / 133  
**Rule:** A task is checked only after its acceptance criteria are met and evidence is recorded in docs/IMPLEMENTATION_LOG.md.

## Phase 0 — Confirm decisions and prepare the environment

- [x] **P0-01** — Confirm the Windows support floor — Windows 11 x64 baseline recorded; exact minimum build remains a pre-release validation item.
- [x] **P0-02** — Install the development toolchain — Verified by Windows Actions run 51604470102: .NET SDK 10.0.405, Visual Studio 18.13.12503.80 with ManagedDesktop and Universal workloads, Windows SDK 10.0.26100.0.
- [x] **P0-03** — Create the source repository — Repository and development branch preserved; README and .gitignore established.
- [x] **P0-04** — Pin the stable SDK baseline — .NET SDK 10.0.405 / runtime 10.0.16 and Windows App SDK 2.7.2 Stable pinned; servicing baseline recorded.
- [x] **P0-05** — Decide packaged versus unpackaged deployment — Packaged WinUI 3 MSIX prototype restored and built for win-x64 in Actions run 51606792928; ADR 0002 selects MSIX and defers OCR to P6-06.
- [x] **P0-06** — Create the task board — All 133 handoff task IDs imported into this tracker.
- [x] **P0-07** — Define the first test machine — Recorded the Windows 11 Home Single Language product-test baseline: 25H2, build 26200.8037, AMD64/x64, Ryzen 3 5425U (4C/8T), 15.4 GiB RAM, and C: 335 GiB total / 221.9 GiB free. Display/DPI testing remains deferred to P11-12.

## Phase 1 — Create the application skeleton

- [x] **P1-01** — Create the solution — Added `ShotBinder.sln`; Windows CI run 51619949177 passed restore, format verification, and Release build.
- [x] **P1-02** — Create the WinUI 3 app project — Packaged x64 WinUI app restores and Release-builds in Windows Actions run 51622075793 with 0 warnings and 0 errors. No test project/TRX results or interactive launch yet.
- [x] **P1-03** — Create the Core project — Added the platform-independent `net10.0` class library with nullable/implicit usings and solution configurations. Windows Actions run 51628500132 passed restore, formatting verification, and Release build (0 warnings, 0 errors). No test project/TRX results exist yet.
- [x] **P1-04** — Create the Infrastructure project — Added a Windows-targeted `net10.0-windows10.0.26100.0` class library referencing Core. PR #5 merged; Windows Actions run 51629860406 passed restore, formatting verification, and Release build.
- [x] **P1-05** — Create the unit-test project — Added `tests/ShotBinder.Core.Tests` with xUnit.net v3 and two Core architecture tests. Windows Actions run 51631976419 passed restore, formatting, Release build, and TRX reporting (2 passed, 0 failed, 0 skipped). PR #6 merged into `feature/v1-development` at `d287fd490269de2280f592ddf239969d654c90c3`.
- [x] **P1-06** — Set nullable reference types — Centralized `Nullable=enable` in root `Directory.Build.props`; App, Core, Infrastructure, and Core.Tests inherit the policy. PR #8 merged into `feature/v1-development` at `8433d0873aa73451b1ebabd5f0b2333cf4f0925b`; integration Windows Actions run 51635751227 passed restore, formatting, Release build, and TRX reporting (2 passed, 0 failed, 0 skipped).
- [ ] **P1-07** — Add the main window — PR #9 merged into `feature/v1-development` at `faa486c18931bdd5279a667c8c09c27bb45ecb4d`. Corrected Windows Actions run #45 and post-merge integration run #46 both passed toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and tests (2 passed, 0 failed, 0 skipped). Keep unchecked until manual Windows 11 launch, 1200 × 800 initial client-area, 800 × 600 minimum-size, resize, close, and relaunch acceptance is recorded.
- [ ] **P1-08** — Add primary navigation — PR #10 merged into `feature/v1-development` at `a6d53ca291da4f501c0c2a717488647ce50958a1`. PR-head Windows Actions run #47 and post-merge integration run #51 passed Release build and tests; PR-head run #47 had 0 warnings, 0 errors, and 2 passed / 0 failed / 0 skipped. The left `NavigationView` exposes Dashboard and Projects plus the built-in Settings destination with placeholder landing content. Keep unchecked until manual destination, keyboard, and resize acceptance is recorded.
- [ ] **P1-09** — Add basic diagnostics logging — Merged by PR #11 at `c70fbb668e6ea27e8565f0410823e4f3f6890e34`. PR-head run #52 and documentation run #54 passed; post-merge integration run [#55](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51728738857) passed with Release build (0 warnings, 0 errors) and six tests (2 Core + 4 Infrastructure, 0 failed, 0 skipped). Keep unchecked until manual Windows log-file acceptance is recorded.
- [ ] **P1-10** — Add a global exception boundary — Merged by PR #12 at `94e8832fecf1495110e68fc215698a59c22d149e`. PR-head Windows Actions run [#57](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51729700357) passed Release build (0 warnings, 0 errors) and eight tests (2 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge run [#58](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51730361364) also passed Release build (0 warnings, 0 errors) and eight tests (2 Core + 6 Infrastructure, 0 failed, 0 skipped); manual Windows exception smoke acceptance remains outstanding.

## Phase 2 — Build project storage and the domain model

- [x] **P2-01** — Add the Project model — PR #13 merged at `f68965cee7f34ff1c4b53671ca56eda0ca167938`. PR-head Windows Actions run [#62](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51731178185) passed formatting, Release build (0 warnings, 0 errors), Core tests (14 passed), Infrastructure tests (6 passed), and TRX summary (20 passed, 0 failed, 0 skipped). Post-merge integration run [#63](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51733125613) also passed formatting, Release build (0 warnings, 0 errors), and all 20 tests (14 Core + 6 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-02** — Add the Session model — PR [#14](https://github.com/armanpreet-singh/ShotBinder/pull/14) merged at `f642ac7f6a01ab43a7d05b06ddd6e8599d307846`. Windows Actions run [#65](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51733737943) passed formatting, Release build (0 warnings, 0 errors), and TRX results (27 Core + 6 Infrastructure tests, 33 passed, 0 failed, 0 skipped). Post-merge integration run [#66](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51737481036) passed formatting, Release build (0 warnings, 0 errors), and 33 tests (27 Core + 6 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-03** — Add the CaptureItem model — PR [#15](https://github.com/armanpreet-singh/ShotBinder/pull/15) merged at `2db1b12c51ec56185fee2cde51e6b3d91f47a30d`. Windows Actions run [#68](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51738249479) passed formatting, Release build (0 warnings, 0 errors), and TRX results (58 Core + 6 Infrastructure tests, 64 passed, 0 failed, 0 skipped). Post-merge integration run [#69](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51748498396) passed formatting, Release build (0 warnings, 0 errors), and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-04** — Define the project folder layout — PR [#16](https://github.com/armanpreet-singh/ShotBinder/pull/16) merged at `6d18bf32ee0baf709ff3c960288b671e2740575d`. PR-head Windows Actions run [#72](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51749441680) passed formatting, packaged WinUI probe, Release build (0 warnings, 0 errors), and 64 tests (58 Core + 6 Infrastructure, 0 failed, 0 skipped). No separate post-merge run was recorded.
- [x] **P2-05** — Sanitize project and file names — PR [#17](https://github.com/armanpreet-singh/ShotBinder/pull/17) merged at `b15fbde3ee5221ef0e1e532613b28a3b9eabf1e4`. Windows Actions run [#73](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51752023347) passed formatting, Release build (0 warnings, 0 errors), and 97 tests (91 Core + 6 Infrastructure, 0 failed, 0 skipped). Post-merge integration run [#74](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51753014566) also passed formatting, Release build (0 warnings, 0 errors), and 97 tests (91 Core + 6 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-06** — Create the project descriptor — PR [#18](https://github.com/armanpreet-singh/ShotBinder/pull/18) merged at `b94c46fe352c29014a184d143a43ce54f79e4782`. Post-merge Windows Actions run [#79](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51756332434) passed toolchain verification, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 102 tests (91 Core + 11 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-07** — Add `Microsoft.Data.Sqlite` — PR [#19](https://github.com/armanpreet-singh/ShotBinder/pull/19) merged at `3bfb1f4c1d51ea01f07470e7cde9a8c529ff1ff0`. PR-head Windows run [#81](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51758648651) and post-merge run [#82](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51759148912) passed restore, formatting, Release build (0 warnings, 0 errors), and 102 tests (91 Core + 11 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-08** — Create the initial SQLite schema — PR [#20](https://github.com/armanpreet-singh/ShotBinder/pull/20) merged at `ccb9c04019886485506f287b699e44328a95e13b`. PR-head Windows Actions run [#84](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51759850678) and post-merge run [#85](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51760184012) both passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 106 tests (91 Core + 15 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-09** — Add schema versioning — PR [#21](https://github.com/armanpreet-singh/ShotBinder/pull/21) merged at `60a5c57f8055cf3bb84bcf3808bf4d3115da93e6`. PR-head Windows run [#89](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51760920135) and post-merge run [#90](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51761408800) both passed toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 113 tests (91 Core + 22 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-10** — Add the project repository — PR [#22](https://github.com/armanpreet-singh/ShotBinder/pull/22) merged at `dc9f78e20891ad7c0bf48be3af01ef97cbe4c853`. PR-head Windows run [#92](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51762665575) and post-merge run [#93](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51763293057) both passed toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 122 tests (91 Core + 31 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-11** — Add the session repository — PR [#23](https://github.com/armanpreet-singh/ShotBinder/pull/23) merged at `0f1206a1b4efcbfb4bb7e7599c5cac478ae98ae7`. PR-head run #95 and post-merge run #96 passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 135 tests (91 Core + 44 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-12** — Add the capture repository — PR [#24](https://github.com/armanpreet-singh/ShotBinder/pull/24) merged at `2bedc603249a93bb5a2ccd2f26dde18caa03d4ae`. Final-head run #98 and post-merge run #99 passed the Windows toolchain checks, packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 150 tests (91 Core + 59 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-13** — Add an atomic file writer — PR [#25](https://github.com/armanpreet-singh/ShotBinder/pull/25) merged at `4fedaa799c0fea55b97b2fcf1f3531d0d71e4779`. PR-head runs #101 and #102 and post-merge run [#103](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51780975128) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 164 tests (91 Core + 73 Infrastructure, 0 failed, 0 skipped).
- [x] **P2-14** — Add storage repository tests — PR [#26](https://github.com/armanpreet-singh/ShotBinder/pull/26) merged at `e6668b3a8db74aacf10866078b864d548fd4f4ec`. Corrected final-head run [#106](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51782418635) and post-merge run [#107](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51782948197) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 167 tests (91 Core + 76 Infrastructure, 0 failed, 0 skipped).

## Phase 3 — Implement projects and sessions in the UI

- [ ] **P3-01** — Build the Dashboard empty state — PR [#27](https://github.com/armanpreet-singh/ShotBinder/pull/27) merged at `6423f7c90ad1d0473a4688fdc2d18309fd5e2a60`. Final-head run [#110](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51784257344) and post-merge run [#111](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51784689734) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 167 tests (91 Core + 76 Infrastructure, 0 failed, 0 skipped). Keep unchecked until the manual Dashboard layout/theme/keyboard smoke test is recorded.
- [ ] **P3-02** — Add Create Project dialog — PR [#28](https://github.com/armanpreet-singh/ShotBinder/pull/28) merged at `3479f340df6129b61ca000ed2e303f42d0bf1ad7`. Final-head run [#113](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51785949160) and post-merge run [#114](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51786286953) passed the packaged WinUI probe, restore, formatting, Release build, and 172 tests (91 Core + 81 Infrastructure, 0 failed, 0 skipped). Keep unchecked until manual dialog, folder-picker, validation, and no-overwrite acceptance is recorded.
- [ ] **P3-03** — Show the project list — Initial implementation merged in PR [#29](https://github.com/armanpreet-singh/ShotBinder/pull/29) at `6b812feb7ce33d043b004d61902223be000aaa6d`; PR #31 added the required read-only aggregate session/capture counts and keeps descriptor-backed entries selectable when counts are unavailable. PR [#31](https://github.com/armanpreet-singh/ShotBinder/pull/31) merged at `2cdeb03529375253b634f99bf1ed9b8be284672d`. post-merge PR #31 run [#127](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51792369026) passed the integration head. Keep unchecked until manual list/count/refresh/persistence/stale-root acceptance is recorded.
- [ ] **P3-04** — Open a project — PR [#31](https://github.com/armanpreet-singh/ShotBinder/pull/31) merged at `2cdeb03529375253b634f99bf1ed9b8be284672d`. Adds read-only descriptor/database validation, exact SQLite DDL version checking, matching Projects-row verification, ordered session loading, and project detail UI with empty/error/back states. Post-merge Windows run [#127](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51792369026) passed packaged WinUI probe, restore, formatting, Release builds, and tests. Keep unchecked until manual project-open/session/back-navigation and no-database-mutation acceptance is recorded.
- [ ] **P3-05** — Rename a project — PR [#32](https://github.com/armanpreet-singh/ShotBinder/pull/32) merged at `9d8693eeb38d50ade3a1ce34206472f18d898ac7`. Adds the Rename project detail-page dialog and a metadata-safe rename service that preserves project identity, root path, sessions, captures, and original screenshots. PR-head run [#128](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51792799599) passed 194 tests (91 Core + 103 Infrastructure, 0 failed, 0 skipped); post-merge Windows run [#131](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51793638483) passed. Keep unchecked until manual rename dialog, keyboard, cancel/save, Projects-list refresh, and restart persistence acceptance is recorded.
- [ ] **P3-06** — Add project deletion confirmation — Merged in PR [#33](https://github.com/armanpreet-singh/ShotBinder/pull/33) at 3560f4fdfadb57de362181b1a3d8b04c3e2a8565. The detail page confirms moving the entire validated project root to the Windows Recycle Bin, retains the recent-project identity for restore, and clears the stale detail-page back stack. PR-head run [#135](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51794462767) and post-merge Windows run [#51804473684](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51804473684) passed; post-merge coverage was 203 tests (91 Core + 112 Infrastructure, 0 failed, 0 skipped). Keep unchecked until manual confirmation/cancel, actual Recycle Bin placement/restore, Projects refresh, and error-path acceptance is recorded.
- [ ] **P3-07** — Add Create Session dialog — Merged in PR [#34](https://github.com/armanpreet-singh/ShotBinder/pull/34) at `b7fbe209e09d38fbbadee8ebc6d852dc5b3cf266`. Adds a named-session dialog and transaction-backed creation of a Ready session with project-scoped ordering after descriptor/database identity and schema validation. Final-head Windows run [#51806440989](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51806440989) and post-merge run [#51807044274](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807044274) passed; the PR-head run passed 214 tests (91 Core + 123 Infrastructure, 0 failed, 0 skipped), with 0 warnings/errors. Manual dialog/persistence acceptance remains pending; keep unchecked until it is recorded.
- [x] **P3-08** — Implement the session state machine — Merged in PR [#35](https://github.com/armanpreet-singh/ShotBinder/pull/35) at `2e3ed458cdbdeb848f36a019af9140f55b53bdef`. Adds the Core transition graph and immutable transition operation; completion requires an explicit UTC end timestamp. Final-head Windows run [#51807587628](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807587628) and post-merge run [#51807954880](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51807954880) passed 250 tests (127 Core + 123 Infrastructure, 0 failed, 0 skipped) with Release builds reporting 0 warnings and 0 errors. P3-08 is domain-only and has no separate interactive acceptance gate.
- [ ] **P3-09** — Add session controls — Merged in PR [#36](https://github.com/armanpreet-singh/ShotBinder/pull/36) at `d46d984c7566f251b165202fc2dddec631c50296`. Adds Start capture, Pause, Resume, and Complete controls with transactional persistence through `SessionLifecycleService`. Final-head Windows run [#51809138933](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809138933) passed 261 tests (127 Core + 134 Infrastructure, 0 failed, 0 skipped) with 0 Release warnings/errors; post-merge run [#51809521788](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51809521788) passed. Keep unchecked until manual Windows lifecycle acceptance is recorded.
- [ ] **P3-10** — Add capture status and counter placeholders — Implemented in PR [#37](https://github.com/armanpreet-singh/ShotBinder/pull/37) on `feature/p3-10-capture-placeholders`, merged at `752a8785385525d4fd3ad1208acbbb2276154f8f`. Session rows display explicit pending status/count placeholders without implying live capture or measured counts. PR-head run [#51810787510](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51810787510) and post-merge integration run [#51811588964](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51811588964) passed 261 tests (127 Core + 134 Infrastructure, 0 failed, 0 skipped) with 0 Release warnings/errors. Keep unchecked until manual Windows UI acceptance is recorded.

## Phase 4 — Integrate Windows screenshot capture

- [x] **P4-01** — Create the clipboard listener host — Merged in PR [#38](https://github.com/armanpreet-singh/ShotBinder/pull/38) at `ac3e8baf6fb3fcfff9eabfdae68b06b1eabbed69`. Adds an invisible HWND_MESSAGE host, a managed `WM_CLIPBOARDUPDATE` event, deterministic same-thread disposal, and six Windows Infrastructure tests for creation, message dispatch, subscriber isolation, independent instances, and cleanup. Final PR-head run [#51814283844](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51814283844) and post-merge integration run [#51814684585](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51814684585) passed 267 tests (127 Core + 140 Infrastructure, 0 failed, 0 skipped) with 0 Release warnings/errors. Clipboard registration, session gating, format detection, byte copying, and lossless image normalization are tracked in P4-02 through P4-07.
- [x] **P4-02** — Register the clipboard format listener — Implemented in PR [#39](https://github.com/armanpreet-singh/ShotBinder/pull/39), merged at `0df894b5103918b65b5ab8c255b7dc0817c98142`. Explicit `AddClipboardFormatListener` registration is owner-thread-only and idempotent; five Windows Infrastructure tests cover registration, thread affinity, disposal, and state. PR-head Windows CI [#51919194320](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51919194320) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 272 tests (127 Core + 145 Infrastructure, 0 failed, 0 skipped). Post-merge integration run [#51919590845](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51919590845) passed 272 tests (127 Core + 145 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.
- [x] **P4-03** — Unregister cleanly — Merged in PR [#40](https://github.com/armanpreet-singh/ShotBinder/pull/40) at `b36c8e6f258eba878446d04062a8e96f40ad6fa0`. Adds owner-thread-only, idempotent `RemoveClipboardFormatListener` handling, preserves registration state on native failure, and unregisters before HWND destruction. PR-head run [#51919832099](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51919832099) and post-merge run [#51920098023](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51920098023) passed 278 tests (127 Core + 151 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.
- [x] **P4-04** — Gate clipboard intake by session state — Merged in PR [#41](https://github.com/armanpreet-singh/ShotBinder/pull/41) at `14bb90ea47ef2cdddfa2ebdb5461450f815db076`. `ClipboardSessionGate` registers and forwards notifications only while the session is `Capturing`, suppressing Ready/Paused/Completed states and validating updates through `SessionStateMachine`. PR-head run [#51920857871](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51920857871) and post-merge integration run [#51923501609](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51923501609) both passed 290 tests (127 Core + 163 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.
- [x] **P4-05** — Detect supported clipboard image formats — Merged in PR [#42](https://github.com/armanpreet-singh/ShotBinder/pull/42) at `d710f796d4288510b61fe7d52cc9559dfad1647e`. `ClipboardImageFormatDetector` reports registered PNG, CF_DIBV5, CF_DIB, and CF_BITMAP in preference order using `IsClipboardFormatAvailable`; seven fake-API Infrastructure tests cover ordering, filtering, fallback, rechecking, and invalid inputs. PR-head run [#51924768366](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51924768366) and post-merge integration run [#51925272739](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51925272739) both passed 297 tests (127 Core + 170 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.
- [x] **P4-06** — Copy clipboard data quickly — Merged in PR [#43](https://github.com/armanpreet-singh/ShotBinder/pull/43) at `55e6923bedaebf6e03fbd803e1ec2d3eba6bd19b`. `ClipboardDataCopier` copies preferred PNG/DIB payloads into process-owned memory, uses `GetDIBits` for CF_BITMAP, retries busy clipboard opens, and releases locks and the clipboard before returning. Thirteen fake-API Infrastructure tests cover selection, fallbacks, cleanup, size limits, bitmap handling, and thread affinity. PR-head run [#51926084559](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51926084559) and post-merge run [#51926976013](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51926976013) both passed 310 tests (127 Core + 183 Infrastructure, 0 failed, 0 skipped), with 0 Release warnings/errors.
- [x] **P4-07** — Convert clipboard image to a lossless capture file — Merged in PR [#44](https://github.com/armanpreet-singh/ShotBinder/pull/44) at `a76ed475cfe75a69eefc3883074c77e233b91470`. Validates PNG signature, chunk structure, critical chunks, IDAT/IEND ordering, and per-chunk CRC checksums before fully decoding pixels through Windows Graphics Imaging, then preserves valid PNG bytes byte-for-byte. DIB/DIBV5/CF_BITMAP DIB payloads are decoded and encoded as lossless PNG. PR-head Windows run [#51931291166](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51931291166) and post-merge integration run [#51931911132](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51931911132) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 320 tests (127 Core + 193 Infrastructure, 0 failed, 0 skipped). Ten Windows Infrastructure tests cover supported image representations, malformed inputs, pixel limits, and cancellation.
- [x] **P4-08** — Add capture staging and verification — Merged in PR [#45](https://github.com/armanpreet-singh/ShotBinder/pull/45) at `2c4f80835c2198122f783ecb697e4ed7273eb49c`. Extends `AtomicFileWriter` with pre-rename staged-file verification and adds `CaptureFileStager` for canonical Originals paths. Four stager tests and two atomic-writer verifier tests cover exact-byte verification, failed-verification cleanup, duplicate destinations, invalid IDs, and cancellation. PR-head Windows run [#51932909017](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51932909017) and post-merge integration run [#51933785985](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51933785985) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 326 tests (127 Core + 199 Infrastructure, 0 failed, 0 skipped).
- [x] **P4-09** — Commit capture metadata — Implemented and merged in PR [#46](https://github.com/armanpreet-singh/ShotBinder/pull/46) at `abb8aac6208086bbaf3c37f4249c547fa1a3a0d0`. `CaptureCommitService` verifies the promoted PNG against the validated image while computing SHA-256, validates current project/session state, allocates a session-scoped sequence, and inserts capture metadata in one SQLite transaction. Thirteen Infrastructure tests added. PR-head Windows run [#51934567162](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51934567162) and post-merge integration run [#51935329931](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51935329931) passed 339 tests (127 Core + 212 Infrastructure, 0 failed, 0 skipped), with Release build at 0 warnings and 0 errors.
- [ ] **P4-10** — Add user-configurable ShotBinder hotkeys — Implementation merged in PR [#47](https://github.com/armanpreet-singh/ShotBinder/pull/47) at `9c53817ff3a10aa7dcf4434f0e279ce76d637e7c`. Adds a configurable global shortcut (default Ctrl + Alt + S) to bring ShotBinder forward, a Win32 RegisterHotKey host, Settings UI, and atomic preferences at `%LOCALAPPDATA%/ShotBinder/settings.json`. Windows-key combinations are excluded; Win + Shift + S remains with Snipping Tool and F12 is excluded. Registration conflicts do not block app startup, failed updates attempt rollback, and settings load before native host creation. Forty-one Infrastructure test cases were added. Latest-head Windows run [#51939193882](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51939193882) passed 380 tests (127 Core + 253 Infrastructure, 0 failed, 0 skipped), with Release build at 0 warnings and 0 errors. Post-merge integration run [#51939665946](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51939665946) passed all Windows CI stages, including the test step. **Keep unchecked until interactive Windows acceptance is recorded.**
- [ ] **P4-11** — Add a system tray icon — Merged in PR [#48](https://github.com/armanpreet-singh/ShotBinder/pull/48) at `8115b5ae7d194168c5846a19df598e5d9d9c2ad3`. Adds the notification-area icon, close-to-tray behavior, Open/Exit actions, TaskbarCreated recovery, and owner-thread native cleanup. Thirteen Windows Infrastructure tests added. PR-head run [#51941048167](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51941048167) and post-merge run [#51941423526](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51941423526) both passed the packaged WinUI probe, formatting, Release build (0 warnings, 0 errors), and 393 tests (127 Core + 266 Infrastructure, 0 failed, 0 skipped). **Keep unchecked until the interactive tray/taskbar smoke test is recorded.**
- [ ] **P4-12** — Add capture notifications — Merged in PR [#49](https://github.com/armanpreet-singh/ShotBinder/pull/49) at `b12fc8a2eb44dba872fc06df0151cbe29f523521`. Adds packaged Windows App SDK notifications through `AppNotificationManager`, privacy-preserving post-commit success text, and activation that returns focus to ShotBinder. PR-head run [#51942832010](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51942832010) and post-merge run [#51943823737](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51943823737) both passed 394 tests (127 Core + 267 Infrastructure, 0 failed, 0 skipped), packaged WinUI probe, formatting, and Release build with 0 warnings/errors. **Keep unchecked until P4-15 composes the capture pipeline and the live notification smoke test is recorded.**
- [ ] **P4-13** — Add Pause/Undo behavior — Merged in PR [#50](https://github.com/armanpreet-singh/ShotBinder/pull/50) at `953dc2d3d7124590530d53e7f0385580632b74ff`. Reuses the persisted Pause/Resume lifecycle and `ClipboardSessionGate` intake suppression, and adds a confirmed **Undo latest capture** action for Capturing/Paused sessions. `CaptureUndoService` transactionally removes only the newest capture, stages the original and any existing thumbnail in a unique operation folder, restores files if metadata deletion fails, and respects foreign-key references from derived assets/comparisons. Six Windows Infrastructure tests cover newest-only removal, paused undo, empty sessions, invalid states, stale snapshots, and dependency-blocked rollback. PR-head run [#51944731162](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51944731162) passed the packaged WinUI probe, restore, formatting, Release build (0 warnings, 0 errors), and 400 tests (127 Core + 273 Infrastructure, 0 failed, 0 skipped). Post-merge run [#51945767581](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51945767581) also passed all stages. **Keep unchecked until interactive Pause/Undo Windows acceptance is recorded.**
- [ ] **P4-14** — Add manual image import — Merged in PR [#51](https://github.com/armanpreet-singh/ShotBinder/pull/51) at `0cc6f5dca0060994f53c3ef07d1376fbccb830a4`. Adds a Capturing-only Windows file picker for PNG, JPEG, BMP, GIF, and TIFF; `ImageFileImporter` decodes through Windows Imaging Component, enforces 256 MiB input/output and 64-million-pixel limits, normalizes to PNG, and preserves the source file. Imports reuse `CaptureFileStager` and `CaptureCommitService` with `CaptureMethod=ManualImport`. Five Infrastructure importer tests plus one end-to-end commit test were added. PR-head Windows run [#51946683966](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51946683966) passed 406 tests (127 Core + 279 Infrastructure, 0 failed, 0 skipped), the packaged WinUI probe, formatting, and Release build with 0 warnings/errors. Post-merge integration run [#51947031839](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51947031839) is queued. **Keep unchecked until interactive image-picker/source-preservation Windows acceptance is recorded.**
- [ ] **P4-15** — Run the 20-screenshot proof of concept

## Phase 5 — Build the gallery and image management

- [ ] **P5-01** — Implement thumbnail generation
- [ ] **P5-02** — Persist thumbnails to disk
- [ ] **P5-03** — Add a bounded thumbnail cache
- [ ] **P5-04** — Create the screenshot gallery grid
- [ ] **P5-05** — Virtualize the gallery
- [ ] **P5-06** — Add single selection
- [ ] **P5-07** — Add multi-selection
- [ ] **P5-08** — Add drag/drop reorder
- [ ] **P5-09** — Add rename
- [ ] **P5-10** — Add delete-to-project-trash
- [ ] **P5-11** — Add image details panel
- [ ] **P5-12** — Add one-image full-resolution viewer
- [ ] **P5-13** — Add gallery sorting and filtering

## Phase 6 — Add screenshot intelligence

- [ ] **P6-01** — Record image metadata at ingest
- [ ] **P6-02** — Add exact duplicate fingerprinting
- [ ] **P6-03** — Add duplicate handling UI
- [ ] **P6-04** — Add best-effort source application metadata
- [ ] **P6-05** — Add editable filename suggestions
- [ ] **P6-06** — Run the Windows OCR feasibility spike
- [ ] **P6-07** — Add opt-in OCR indexing only if P6-06 passes

## Phase 7 — Build compression and resizing

- [ ] **P7-01** — Define the image-processing interface
- [ ] **P7-02** — Verify built-in codec support
- [ ] **P7-03** — Create single-image resize
- [ ] **P7-04** — Add JPEG quality control
- [ ] **P7-05** — Add lossless PNG optimization path
- [ ] **P7-06** — Add the compression settings panel
- [ ] **P7-07** — Add the sequential batch queue
- [ ] **P7-08** — Add progress and cancellation
- [ ] **P7-09** — Save outputs as derived assets
- [ ] **P7-10** — Add approximate target-size mode
- [ ] **P7-11** — Decide WebP support

## Phase 8 — Add screenshot comparison

- [ ] **P8-01** — Add comparison pair selection
- [ ] **P8-02** — Build side-by-side comparison
- [ ] **P8-03** — Add synchronized zoom and pan
- [ ] **P8-04** — Build opacity overlay
- [ ] **P8-05** — Define mismatched-dimension behavior
- [ ] **P8-06** — Add basic difference visualization
- [ ] **P8-07** — Save comparison metadata
- [ ] **P8-08** — Add comparison export

## Phase 9 — Build PDF and DOCX generation

- [ ] **P9-01** — Define a common document specification
- [ ] **P9-02** — Create local HTML templates
- [ ] **P9-03** — Initialize WebView2 lazily
- [ ] **P9-04** — Generate a basic PDF
- [ ] **P9-05** — Add page and print settings
- [ ] **P9-06** — Add one-image-per-page layout
- [ ] **P9-07** — Add two- and four-image layouts
- [ ] **P9-08** — Add gallery and detailed-report layouts
- [ ] **P9-09** — Add captions and numbering
- [ ] **P9-10** — Add PDF headers/footers/page numbers
- [ ] **P9-11** — Create a basic DOCX generator
- [ ] **P9-12** — Add DOCX page layouts
- [ ] **P9-13** — Add DOCX headers/footers/page numbers
- [ ] **P9-14** — Add export validation and cleanup

## Phase 10 — Build one-click project handoff

- [ ] **P10-01** — Create the export selection dialog
- [ ] **P10-02** — Copy selected original screenshots
- [ ] **P10-03** — Copy selected derived assets
- [ ] **P10-04** — Include selected documents
- [ ] **P10-05** — Write package manifest
- [ ] **P10-06** — Add README generation
- [ ] **P10-07** — Create ZIP archive
- [ ] **P10-08** — Verify the ZIP archive
- [ ] **P10-09** — Add export progress and cancellation

## Phase 11 — Recovery, performance, and release hardening

- [ ] **P11-01** — Add startup recovery scan
- [ ] **P11-02** — Add missing-file handling
- [ ] **P11-03** — Add orphan-file handling
- [ ] **P11-04** — Handle disk-full errors
- [ ] **P11-05** — Handle locked files and access denied
- [ ] **P11-06** — Add performance instrumentation
- [ ] **P11-07** — Measure idle resource use
- [ ] **P11-08** — Test 500-capture project
- [ ] **P11-09** — Test bounded thumbnail memory
- [ ] **P11-10** — Test 100-image compression batch
- [ ] **P11-11** — Test PDF resource release
- [ ] **P11-12** — Test DPI and multi-monitor behavior
- [ ] **P11-13** — Audit privacy and network behavior
- [ ] **P11-14** — Build and test the MSIX installer
- [ ] **P11-15** — Complete release smoke test

## Milestone gates

| Milestone | Status | Gate |
|---|---|---|
| M0 — Environment ready | In progress | App builds and launches on the documented test OS |
| M1 — Project foundation | Not started | Create/reopen projects and sessions; data survives restart |
| M2 — Capture proof | Not started | 20 Snipping Tool captures enter the active session exactly once |
| M3 — Usable workspace | Not started | Gallery organization and 500-item virtualization pass |
| M4 — Processing | Not started | Derived resize/compression outputs preserve originals |
| M5 — Compare | Not started | Side-by-side and overlay comparisons save/reopen |
| M6 — Documents | Not started | PDF and DOCX outputs pass validation |
| M7 — Handoff | Not started | Selected ZIP package validates |
| M8 — V1 release | Not started | Recovery, performance, privacy, installer, and end-to-end checks pass |

## Current blockers and notes

- P0-02 requires a Windows development environment with the selected Visual Studio workloads, .NET 10 SDK, and Windows SDK. Repository access cannot verify those local installations.
- The exact minimum Windows 11 build will be recorded after API compatibility and test-machine validation, before release.
- P0-05 selected packaged WinUI 3 MSIX deployment. The temporary prototype build passed in Actions run 51606792928. P1-02 added the packaged `ShotBinder.App` project; its x64 Release build passed in Actions run 51622075793.
- Windows OCR is deferred from the V1 baseline to the P6-06 feasibility spike. Do not add OCR dependencies to capture, storage, or export foundations.
- `ShotBinder.sln`, packaged App, platform-independent Core, Windows-targeted Infrastructure, and both test projects are present. P1-09 through P1-10 are merged with green automated CI; their manual Windows acceptance remains outstanding. PR #31 is merged at `2cdeb03529375253b634f99bf1ed9b8be284672d`; post-merge Windows run #127 passed. PR #32 merged P3-05 at `9d8693eeb38d50ade3a1ce34206472f18d898ac7`; post-merge Windows run #131 passed. P3-01 through P3-07 and P3-09 implementation changes are merged, but each remains unchecked until its manual Windows acceptance is recorded. P3-06 merged in PR #33 at `3560f4fdfadb57de362181b1a3d8b04c3e2a8565`; post-merge Windows run [#51804473684](https://github.com/armanpreet-singh/ShotBinder/actions/runs/51804473684) passed 203 tests (91 Core + 112 Infrastructure, 0 failed, 0 skipped). P3-07 merged in PR #34 at `b7fbe209e09d38fbbadee8ebc6d852dc5b3cf266`; PR-head Windows run #51806440989 and post-merge run #51807044274 passed. P3-08 merged in PR #35 at `2e3ed458cdbdeb848f36a019af9140f55b53bdef`; final-head run #51807587628 and post-merge run #51807954880 passed.
