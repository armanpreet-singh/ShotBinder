# Testing strategy

## Test layers

- Core unit tests: domain validation, session state transitions, sequencing, path sanitization, and use cases without WinUI dependencies.
- Infrastructure/storage tests: SQLite repositories, atomic file writes, project reopen, duplicate handling, and recovery behavior.
- Windows integration tests: clipboard notifications, WIC codecs, file/folder pickers, tray behavior, notifications, WebView2, and MSIX behavior.
- End-to-end/manual tests: Snipping Tool capture, 20-capture proof, gallery behavior, and the full release journey.

## CI boundaries

GitHub Actions uses a Windows runner. Automated build and test checks run when ShotBinder.sln and test projects are present. Tests requiring an interactive Windows desktop must be identified explicitly and must not be reported as passing when they were skipped.

The workflow publishes a TRX summary to the job summary and retains build/test logs when a job fails.

## Completion evidence

For each task, record the command, environment, pass/fail/skip result, and any manual validation still required in docs/IMPLEMENTATION_LOG.md and docs/RESUME_CHECKPOINT.md.
