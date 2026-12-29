# Contributing to ShotBinder

## Development workflow

1. Read docs/RESUME_CHECKPOINT.md before starting work.
2. Verify the checkpoint against the current branch, roadmap, source tree, commit history, task tracker, and GitHub Actions.
3. Select the next verified incomplete, dependency-ready task in ROADMAP.md.
4. Read the relevant architecture and decision records before changing code.
5. Make one focused, reviewable implementation chunk.
6. Add or update tests, run the relevant checks, and review failure/cancellation and resource-disposal paths.
7. Update ROADMAP.md, CHANGELOG.md, applicable technical docs, and docs/IMPLEMENTATION_LOG.md.
8. Update docs/RESUME_CHECKPOINT.md before ending the chunk.
9. Commit the verified chunk with its task ID(s) in the message.

Do not restart completed tasks or mark work complete without acceptance evidence.

## Coding conventions

- Use clear C# names and small, focused types.
- Enable nullable reference types and address warnings rather than suppressing them without reason.
- Keep Core independent of WinUI and Windows UI assemblies.
- Isolate Windows-specific APIs behind Infrastructure interfaces/adapters.
- Use async I/O and CancellationToken for long-running work.
- Dispose streams, bitmaps, encoders, and WebView2 resources promptly.
- Preserve original screenshots; processed assets belong under Derived/.
- Avoid unnecessary packages, abstractions, services, polling, and network dependencies.

## Branching and commits

- Integration branch: feature/v1-development.
- **All changes must go through a pull request targeting feature/v1-development.** Create a short-lived task branch from the latest integration-branch head, commit the focused task chunk there, and open a PR. Do not commit directly to feature/v1-development or the default branch.
- Do not develop directly on the default branch.
- Use focused commits with task IDs, for example:
  - P2-01: add Project domain model
  - P4-07: save clipboard image as PNG
  - docs: update implementation checkpoint
- Never rewrite or delete existing user commits.
- Do not merge to the default branch automatically.

## Testing

- Run the relevant unit/integration tests and a Release build on Windows.
- Keep platform-independent Core tests separate from tests that require a real Windows desktop session.
- Do not report UI or clipboard integration tests as passing unless they ran on a suitable Windows desktop.
- Record exact commands, results, and any skipped checks in the implementation log and resume checkpoint.

## Pull requests

- Keep PRs focused on one task or a tightly coupled task group.
- Include task IDs, acceptance evidence, test results, and documentation changes.
- Identify manual Windows validation that CI cannot perform.
- Do not merge without explicit review/authorization. PRs remain open until the user explicitly authorizes merging.

## Documentation maintenance

After every completed implementation chunk, synchronize:
- ROADMAP.md
- CHANGELOG.md
- Relevant files under docs/
- docs/IMPLEMENTATION_LOG.md
- docs/RESUME_CHECKPOINT.md

The checkpoint is a quick recovery snapshot, not a substitute for the roadmap or detailed implementation log.
