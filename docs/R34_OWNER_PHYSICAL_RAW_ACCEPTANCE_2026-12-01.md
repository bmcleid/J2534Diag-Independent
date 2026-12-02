# R34 actual SRX raw-response/value acceptance — December 1, 2026 Eastern

**CONFIRMED: remaining-objective bullets 2 and 3 are complete for the tested managed connection and six standard Mode01 channels.** The original owner-supplied R34 report independently verifies every received response against its exported decoded value. The previous missing physical raw-response evidence gate is CLOSED. No repeat scan, owner command, screenshot, new build or CI run is required.

## Original evidence and identity

Original private upload `R34-SRX-Raw-Verification.csv`, Library `libfile_f3d84f1ee54c8191bea508cf6afd3318`: **413,761 bytes**, SHA256 `2be76759f89ffa92761a890e3266c32030caace171b1ac79947b07e1e6d62f9c`. Read original local bytes directly; all713data rows contain exactly16columns. The original CSV is retained privately; the repository stores this derived acceptance and [structured audit](evidence/R34_OWNER_PHYSICAL_RAW_AUDIT_2026-12-01.json), not the full private recording.

All713rows identify R34/source `f87952d2eb1ee1564e266e86d0ad8dcb7c1662ff` and EXESHA256 `bd05d07bd7fa261e0808157ec8114504c4eb9c4a9a0bae01322a070388bb14d7`, matching the exact delivered/preserved accepted executable. All706session rows identify VIN `3GYFNEE31CS519173`, one session `e4b2203ed4514b62bc3a1f5c8c9e147e`, Managed active diagnostics / BITS_11 / FuelTrims Mode01. Metadata/summaries have expected blank VIN/session context. Embedded identity matches the package and prior procedure; no new independent owner-process/loaded-module enumeration is claimed. Previously verified selected TOPDONV1.17AMD64 registered DLL and original managed receiver evidence are reused; no driver change is reported.

## Independent original-byte recalculation

Ran committed `tools/verify_scalar_report.py` against the original uploaded file: **PASS;681verified Mode01 observations;0unverified;0errors**. It validates original frame hex/length,11-bit response identifier, single-frame PCI, positive41service, PID, expected data width, RxStatus/protocol/source and independently recomputed value. Every observation retains its own original bytes; no inverse reconstruction from decoded values was used. All actual observations are source0x7E8/Mode01, RxStatus0x00000000. Address alone does not establish ECU identity.

| PID | Channel | Observations | Saved minimum | Saved maximum |
|---|---|---:|---:|---:|
|0C|Engine RPM|114|618.75rpm|653.75rpm|
|06|STFT bank1|114|-2.34375%|3.90625%|
|07|LTFT bank1|114|2.34375%|2.34375%|
|08|STFT bank2|113|-2.34375%|3.90625%|
|09|LTFT bank2|113|7.8125%|7.8125%|
|11|Throttle position|113|18.431372549019606%|18.431372549019606%|

Actual original examples, one first response for each PID (asynchronous, not one atomic snapshot):

| PID | Response payload after identifier, excluding padding | Independent calculation | Saved value |
|---|---|---|---|
|0C|04 41 0C 09 E2|(256×9+226)/4|632.5rpm|
|06|03 41 06 7F|(127-128)×100/128|-0.78125%|
|07|03 41 07 83|(131-128)×100/128|2.34375%|
|08|03 41 08 85|(133-128)×100/128|3.90625%|
|09|03 41 09 8A|(138-128)×100/128|7.8125%|
|11|03 41 11 2F|47×100/255|18.431372549019606%|

Original padding is retained verbatim in RawFrameHex (including AA), not used as PID data. Original monotonic received ticks preserve association. All681session/source/PID/receipt-tick keys are unique and ordered globally/perPID; six lifetime summaries exactly match the retained observations. Four genuine zero observations remain distinct from blank state values.

## Counts and freshness

713data records =706retained session records +1export metadata +6PID summaries. Events:1SessionStart,18State,681Observation,1SourceSelected,1SessionState,1SessionStop,1StopCompleted,2Disconnect,1ExportMetadata,6PidSummary. State rows are12Unknown and6Stopped with blank values and no invented raw frame. **No Stale transitions** in this session. All681observations Fresh at acceptance; recorded age0.108–295.605ms. PerPID median receipt intervals0.469–0.472seconds; maximum1.901seconds (PID08). This is a bounded session, not guaranteed future cadence.

683eligible scalar frames =681accepted +2InactiveOrGenerationDiscarded. Coalesced/queue-capacity/UI/decode/report rejects and evicted rows all0. Other ignored frames628NonScalarOrInvalidIgnored: aggregate only, individual causes unassigned. The2inactive/generation discards have no individual recorded PID/timestamp and are not assigned an invented shutdown location. These counters do not prove complete bus capture. No driver/worker/cleanup error event is reported.

## Actual lifecycle — Eastern

| Time | Evidence |
|---|---|
|14:28:17.774|SessionStart|
|14:29:14.952|SessionStop; Stopped state|
|14:29:15.055|StopCompleted: workers joined, filters cleared, receive ownership released|
|14:29:16.941|Disconnect Pending|
|14:29:17.462|Disconnect Succeeded|
|14:30:25.867|ExportMetadata: SessionState=Stopped;DisconnectOutcome=Succeeded|

Actual start-to-stop interval approximately57.178seconds. Exactly one ordered Pending/Succeeded pair follows StopCompleted and precedes export; no observation follows SessionStop. This corroborates successful manual stop/disconnect/export with final outcome retained. It is not a repeat of close-time failure-dialog acceptance.

## Completion disposition

- **Bullet2 COMPLETE:** previously confirmed exact R33/provider/actual VIN connection/stop/disconnect/export evidence remains accepted; R34 report additionally corroborates the tested managed configuration and successful lifecycle. No repeated driver/registry test was needed.
- **Bullet3 COMPLETE:** actual six-channel reception/display/report evidence from R33 is retained; the R34 actual recording now supplies the missing received-byte-to-decoded-value comparison for all681observations. Offline formulas/queue/freshness/zero/missing handling and R33 sustained software evidence are reused. This closes the operational/raw-response correctness gate.
- **R34 accepted at this bounded physical managed/scalar/report scope.** R33 remains the previously demonstrated fallback, R30 older owner fallback. Exact R34 package was already preserved in feature commit4ea009be0e242af371a8a40739f957a38737ef49; rechecked package CRC/EXE/hash, not rebuilt or preserved again. DraftPR32 remains open/unmerged; preserve commit still must reach master before feature deletion. No merge is authorized here.
- Independent physical sensor calibration, universal/native-receiver compatibility, Mode06/GM misfire interpretation, proprietaryTCM/TFP and vehicle mechanical diagnosis are not established by this session. These limits do not reopen completed bullets2/3 or require a new calibration campaign.

The original R33 file still lacks raw bytes; that historical limit is preserved, not rewritten. Its missing evidence is now supplied by a separate correctly identified actual R34 recording. No further owner action for bullets2/3. No new vehicle operation, diagnostic transmission, test suite, Actions job, source-code change, executable or merge performed during this file analysis.
