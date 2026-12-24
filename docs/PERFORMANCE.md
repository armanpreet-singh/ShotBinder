# Performance and resource requirements

## Required behavior

- Do not decode all original images when opening a project.
- Virtualize the gallery and decode only visible/near-visible thumbnails.
- Keep a bounded LRU thumbnail cache; initial application-managed decoded-thumbnail target is 64 MB.
- Load a full-resolution image only for the detail viewer or one active processing job.
- Process one full-resolution image at a time by default.
- Dispose streams, bitmaps, encoders, and WebView2 resources promptly.
- Avoid periodic clipboard polling and idle OCR/AI/duplicate scans.
- Use bounded background queues and cancellation.
- Avoid unnecessary duplicate full-resolution copies.

## Measurement scenarios

Measure blank-app startup, tray-idle memory, capture-to-gallery latency, gallery scrolling, thumbnail cache eviction, 100-image sequential processing, PDF export peak memory, and WebView2 release on a documented Windows test machine.

The handoff's scenarios are test targets, not marketing claims. Numeric RAM/startup budgets must be set from measured builds rather than invented in advance.

## Current status

No application build or performance measurement has been run. The initial test-machine profile is pending P0-07.
