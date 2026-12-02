# J2534Diag independent Windows preview

Current accepted correction: **R35 — bounded Mode06 result completion**. [Exact original-response replay, Windows gauge/export acceptance and git-preserved package](docs/R35_MODE06_RESULT_TIMING_CORRECTION_2026-12-01.md). Six original cylinder pairs including the retained A7reply are accepted in the corrected replay. Availability remains300ms; resultwait500ms; source/MID/session/expiry guards remain. Bullet4's agreed correction is complete; no new R35physical test claimed or requested. R34 remains the physical fallback. [PR #32](https://github.com/bmcleid/J2534Diag-Independent/pull/32) merged the R34/R35 source and exact preserved packages into master at `4ffb4d7813328959c081eac9af6a55c0b4592e35`.

Integrated scalar correction: **R34 preserves original received scalar frames and RxStatus with saved observations**, plus independent offline byte-to-value verification. [Windows acceptance, exact package identity and preserved evidence](docs/R34_SCALAR_RAW_EVIDENCE_2026-12-01.md). PR #32 is merged; actual R34 physical response/value and lifecycle acceptance is recorded, and earlier fallbacks remain retained. No repeat vehicle session or immediate download/install requested.

J2534Diag provides CAN capture, six standard Mode01 scalar displays and observed-history charts, bounded experimental Mode06 discovery, and offline review of saved evidence. This workstream is separate from OneApp, Vgate, GenericDiagnosticTool and GM ECU Simulator.

## Earlier R33 integration checkpoint (historical)

R33 is the latest **offline software-accepted** preview: runtime source `666e60440f4b5e7954ff7f15d0dcb421f0485d5e`. R30 remains the owner-PC fallback. Exact accepted R30/R31/R32/R33 ZIPs and checksums are preserved on `master`. The complete reviewed R33 preview source/history was integrated into master through [PR #31](https://github.com/bmcleid/J2534Diag-Independent/pull/31), merge `3173542719954b687401c95cb79a7a7c6c2cfda1`. The historical stacked PRs remain archival Draft records, explicitly marked as incorporated; they are not pending implementation tasks.

- CAN recording/import retains raw provenance and explicit integrity limits. Historical native capture evidence does not prove lossless bus capture or current installed-driver compatibility.
- Fuel Trims distinguishes source, freshness, unknown and genuine zero. R33 excludes disabled prerequisites from new chart points; its sustained synthetic checks cover 7,200 observations, not actual Cadillac accuracy or real-time throughput.
- Experimental Mode06 discovery requests only advertised implemented monitors within its bounds. Saved results preserve raw values, unknown scaling and outcomes. GM reference labels do not establish this SRX's installed support or live cylinder activity.
- Scalar Schema2 CSV review and separate `.mode6.json` review operate offline. R29 scalar sample opening and R32 Mode06 sample opening were observed on the owner PC at their recorded scopes.
- Close/export failure recovery preserves in-memory evidence. Reports are bounded; autosave, crash recovery and recovery of evicted detail are not established capabilities.

See the [release readiness and usage record](docs/J2534DIAG_R33_RELEASE_READINESS_2026-11-29.md), [R33 evidence](docs/R33_SUSTAINED_SCALAR_REVIEW_2026-11-29.md), and [current owner handoff](docs/NATIVE_GUI_PREVIEW_HANDOFF_2026-10-26.md). Broader compatibility, proprietary TCM/TFP decoding, exact installed Mode06 support/scaling and sustained vehicle accuracy remain UNVERIFIED.

## Offline use

No adapter or vehicle connection is needed to review saved reports. Windows and .NET Framework 4.8.1 are required to run the accepted Windows application; Visual Studio is needed only to build source.

1. Use an already extracted accepted package and launch `J2534Diag.exe` while disconnected. Keep its supporting files together.
2. For this application's scalar Schema2 CSV, select **Saved session → Open saved session…**.
3. For a `.mode6.json` report, select **Misfire Monitor → Open Mode06 report…** while disconnected. This opens a separate offline viewer; it does not require Connect.
4. Use the viewer's filters, search and selected-record details. Synthetic examples are demonstrations, not vehicle evidence. Recorded exporter/hash/VIN fields are claims; the file hash identifies the opened bytes.

No new installation, scan or screenshot is requested. A new ZIP is delivered only when there is a specific owner-use purpose; intermediate work stays in the project record.

## Connection modes — reference only

Connect is a separate operation. The managed capture-only choice opens a receive channel without application VIN/PID requests. Native capture preparation checks the selected DLL; its provider opens later at CAN Listener Start. Capture-only does not disable electrical CAN acknowledgements by the adapter.

Explicit active diagnostics can send VIN requests (Mode09/02 and UDS22/F190 fallbacks). Selecting Fuel Trims or Misfire Monitor on an active connection can start Mode01 polling or bounded Mode06 discovery, including applicable ISO-TP flow control. Automatic VIN identification applies to active mode only. None of these vehicle operations is requested by the offline instructions above.

**Clear Charts** clears chart history in the application; it is not a vehicle DTC or adaptation reset. This preview makes no verified SRX programming, actuation or proprietary transmission-decoding claim.

## Source development

Use current `master` as the maintained source baseline and follow `AGENTS.md`, the shared coordination gate and the linked evidence records. Building requires Visual Studio 2022, the .NET Framework 4.8.1 targeting pack and restored NuGet dependencies. A fresh rebuild is not an accepted historical package; do not relabel it as one. The cumulative source integration is complete; do not replay the historical stacked PRs or delete their branches as routine cleanup.

See the [source integration completion record](docs/J2534DIAG_SOURCE_INTEGRATION_COMPLETED_2026-11-30.md) for exact verification and retained evidence. See the repository license for terms.
