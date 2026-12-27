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

Windows CI builds and test runs are recorded in the implementation log. No numeric application performance measurement has been run; the documented Windows test-machine profile is recorded in the implementation log.


## Thumbnail cache implementation status

P5-03 adds the App-owned `ThumbnailBitmapCache` with a 64 MiB resident decoded-pixel budget. The cache stores independent BGRA8 `SoftwareBitmap` copies, keys entries by project and capture IDs, and evicts least-recently-used entries until a new item fits. A single preview larger than the entire budget is rejected without displacing current entries. Cache-hit results are caller-owned copies and must be disposed by the gallery/view code; these outstanding copies are outside the resident cache budget and remain subject to the gallery virtualization limits in P5-05.

P5-04 connects the session gallery to persisted thumbnails and the cache. P5-05 hosts the grid in a bounded ScrollViewer with a virtualizing ItemsRepeater/UniformGridLayout; ElementPrepared loads thumbnails for realized viewport/near-viewport cards, while ElementClearing cancels pending work and releases display sources. The metadata list remains materialized for the selected session, but decoded display images are not created for every capture. The 64 MiB value is the resident decoded-pixel cache budget, not a measured total-process memory guarantee. A 500-capture scroll/recycle test and numeric performance measurements remain pending.
