# Performance and resource requirements

## Required behavior

- Do not decode all original images when opening a project.
- Virtualize the gallery and decode only visible/near-visible thumbnails.
- Keep a bounded LRU thumbnail cache; the initial application-managed decoded-thumbnail target is 64 MiB (67,108,864 bytes). The cache accounts BGRA8 decoded pixels at four bytes per pixel, evicts the least-recently-used entry when required, and disposes evicted bitmaps.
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


## Thumbnail cache implementation status

P5-03 adds the App-owned `ThumbnailBitmapCache` with a 64 MiB resident decoded-pixel budget. The cache stores independent BGRA8 `SoftwareBitmap` copies, keys entries by project and capture IDs, and evicts least-recently-used entries until a new item fits. A single preview larger than the entire budget is rejected without displacing current entries. Cache-hit results are caller-owned copies and must be disposed by the gallery/view code; these outstanding copies are outside the resident cache budget and remain subject to the gallery virtualization limits in P5-05.

The cache does not yet load or decode gallery items. P5-04/P5-05 connect visible and near-visible gallery items to on-demand thumbnail loading and cache population. Performance measurements remain pending on the documented Windows test machine; the 64 MiB value is an initial application-managed cache budget, not a measured total-process memory guarantee.
