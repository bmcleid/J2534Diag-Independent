# J2534Diag — final practical acceptance record

December 2, 2026 Eastern. Owner: **Part 4 — Analyze J2534Diag**, within the 2012 Cadillac SRX project. Vehicle: 2012 Cadillac SRX Performance Collection AWD, 3.6 L V6. This independent utility remains separate from OneApp, Vgate, GenericDiagnosticTool and GM ECU Simulator.

**Original bullet 6 COMPLETE after the actual R35 physical evidence review on December 3.** The original six-item practical acceptance workstream now closes for the documented supported capabilities and explicit limits. [Actual R35 owner acceptance](R35_OWNER_PHYSICAL_ACCEPTANCE_2026-12-03.md) and its independent audit supply the formerly missing physical gate. Earlier documentation-only closure was corrected before this result; it is not the basis for acceptance.

**Decision: ACCEPTED for the finite independent Windows preview capabilities below.** R35 is the latest software-accepted correction. R34 remains the known physical fallback for its demonstrated managed/scalar/report workflow, with its original Mode06 A7 timing limitation retained. R33 supplies earlier exact driver/connection/display/lifecycle evidence. Actual December 2 R35 Mode06 reception/report/stop/disconnect is now confirmed. No claim is made that one build was physically tested in every capability or failure condition.

Initial documentation review master: `a7afbcfaade65d1182338ac005bfce03ce191232`; actual R35 evidence review master: `8f432c36cd89e07a76f5baa8314702f2a96f015c`. Runtime source remains `51099eedba853f7680d4e2274322347872fbe0d2`. No application code, executable, package, suite, hosted build or vehicle operation is created by this acceptance record.

## Current physical acceptance — reviewed December 3, 2026 Eastern

**CONFIRMED PASS:** actual December 2 R35 owner reports match the accepted running EXE and project VIN; all12Mode06 result records match original payloads for advertisedA2–A7, including cylinder6history0/current0. Owner confirms **both cylinder6gauges showed values; no disconnect error**. Mode06Stopped14:48:11.6767695Eastern precedes finalDisconnectPending14:48:13.0751841/Succeeded14:48:13.4413141 and both exports. Earlierpre-session disconnectpair retained separately; the lifecycleCSV is deliberately event-only, not a new scalar session.

[Actual R35 acceptance and exact original-file identities](R35_OWNER_PHYSICAL_ACCEPTANCE_2026-12-03.md); [independent audit](evidence/R35_OWNER_PHYSICAL_AUDIT_2026-12-03.json). Originalsix-item practical acceptance now closes at the documented capabilities and limits using actualR35evidence, not documentation alone. Previous no-physical-R35/pending statements describe dated earlier checkpoints. R35 is accepted at this managedMode06/report/stop/disconnect scope plus prior software acceptance; R34/R33/R30 remain fallbacks. No further scan/build/owner command is needed. Timing guarantees, native/universal compatibility, lossless capture and mechanical diagnosis remain unverified.

## Closure history

The December 2 documentation closeout initially overstated full project closure. Correction `a4b0b89fa7b6e83280b75ce39badb40d2629d261` restored the then-missing physical R35 gate. The newly supplied actual December 2 files and December 3 owner display/error confirmation now satisfy it. Original files, previous software/physical milestones and both the overstatement and correction remain recoverable in git history. This current acceptance is based on the new evidence; no earlier result is rewritten as having tested R35.

## 1. Accepted capabilities and evidence classes

**CONFIRMED** means supported by the identified evidence and conditions. Software tests, owner-PC observations and actual vehicle records are distinguished below. A field read from a saved report is not independent authentication of its producer or physical accuracy.

| Capability | Verified software behavior | Verified owner-PC/RLink/SRX evidence | Accepted boundary |
| --- | --- | --- | --- |
| Managed active connection and lifecycle | Exclusive receive ownership, stop/join, cleanup, final-outcome reporting and retained-failure recovery have their recorded offline coverage. | Exact accepted R33 EXE, selected TOPDON V1.17 x64 DLL identity, correct-VIN connection, scalar reception and successful stop/disconnect/export were observed. Actual R34 recording additionally verifies its stop/disconnect/export order. Actual R35 now records correct project VIN,12Mode06results, stop and final successful disconnect/export; owner confirms no error. | Demonstrated R33/R34 managed configuration plus actual R35 managed Mode06/report/stop/disconnect. An independently enumerated loaded vendor DLL module and every-provider compatibility are not established. |
| Six standard Mode01 channels | RPM, STFT/LTFT banks 1/2 and throttle formulas; responder separation; freshness, unknown/stopped/stale and genuine zero; disabled prerequisites and bounded chart history have accepted coverage. R33 sustained suite: 7,200 synthetic accepted observations. | R33 screenshot/report supplied all six channels. Actual R34 original response bytes match all 681 exported values, with six PID counts 114/114/114/113/113/113. | A bounded actual observation period, not independent sensor calibration, infinite-duration throughput or lossless raw-bus capture. |
| Scalar CSV evidence and offline review | Sixteen-column Schema2, original response bytes/RxStatus in observation Details, counters, errors and final disconnect outcome; strict read-only Saved session viewer. R29 parser/UI acceptance and R34 raw verification are retained. | Actual R34 has one Pending/Succeeded disconnect pair after StopCompleted and before export, with Succeeded/Stopped metadata. Owner-PC synthetic example opening verified the viewer at its recorded build. | Saved observations are UI-accepted/bounded; dropped/coalesced/evicted detail is not reconstructed. Recorded exporter/VIN/hash fields are claims; file SHA identifies opened bytes. |
| Mode06 advertised discovery and raw reporting | Bounded same-responder advertisement chain, implemented/enabled result gating, raw/TID/UASID/min/max retention, negative/timeout/ignored evidence and guarded sessions. R31 discovery and R32 report/viewer checks apply to unchanged paths. | Actual R34 source0x7E8 advertisesA2–A7, notA8/A9, retaining all six original replies with A7late/ignored. Actual R35 separately advertises the same support and accepts all12result records, including A7zeros. | Source address alone is not ECU identity. Requests in the report are scheduled-send claims; replies are the corroborating receive evidence. |
| Corrected Mode06 result acceptance | Exact-R34 witness reproduced the late boundary. R35 result wait 500 ms, availability 300 ms; Windows 46797585827 passed 49 model +34 actual production UI/export checks. All 12 original result records match original payloads in corrected replay. | Actual R35 original payloads independently match all12accepted result records, including cylinder6history0/current0. Owner confirms both cylinder6gauges showed values. | Prior replay timing is reconstructed logical timing. Current physical A7request-to-result UTC is35.8697ms; it does not recreate >300ms delivery. The prior offline boundary checks remain necessary evidence. Bounded app policy after Send does not preempt blocked native calls. |
| CAN Listener capture/import and integrity | Managed/direct-native receive paths, disk/memory accounting, source provenance, rejection/overflow handling, stop/retained-owner recovery and six-column offline import have their existing scoped tests and historical capture records. | Historical native recordings retain their original build/conditions. They are not a fresh current R35 native-driver acceptance. | Optional receiver path remains experimentally qualified. No whole-bus losslessness, hardware-timestamp timebase, electrical silence or every-driver compatibility claim. |
| Close/save/disconnect and retry | R28 baseline, real native dialog and failure-recovery suites verify destination-before-disconnect, Cancel retaining connection, failure retaining report/resources, final disconnect before scalar export, save retry without a second disconnect and reconnect-control refresh. | Actual R33/R34 manual stop/disconnect/export verifies its recorded success path. | Injected failures and native dialog coverage are offline evidence, not a newly observed physical driver refusal. |

Sources: [R33 readiness/evidence map](J2534DIAG_R33_RELEASE_READINESS_2026-11-29.md), [R33 physical acceptance](R33_OWNER_PHYSICAL_SCALAR_ACCEPTANCE_2026-12-01.md), [R34 physical raw acceptance](R34_OWNER_PHYSICAL_RAW_ACCEPTANCE_2026-12-01.md), [R28 close ordering](R28_FINAL_DISCONNECT_CLOSE.md), [R28 failure dialogs](R28_FAILURE_DIALOG_COMPLETION_2026-11-27.md), [R29 saved review](R29_SAVED_SESSION_REVIEW.md), [R31 discovery](R31_MODE06_DISCOVERY_2026-11-28.md), [R32 report](R32_MODE06_REPORT_2026-11-29.md), [R35 acceptance](R35_MODE06_RESULT_TIMING_CORRECTION_2026-12-01.md), and [current defect ledger](BULLET5_DEMONSTRATED_DEFECT_CLOSEOUT_2026-12-02.md).

## 2. Mode06 meaning, unsupported functions and experimental interpretations

The actual installed report and previously checked applicable GM references corroborate A2–A7 as reference cylinders 1–6, TID 0B as driving-cycle EWMA/history and TID 0C as last/current driving-cycle count, with UASID 0x24 count scaling 1/bit. These are reporting-period results, not instantaneous live counters or a mechanical diagnosis. GM labels in the general-purpose UI remain reference/unverified labels, not a universal vehicle dictionary.

| Interpretation | Disposition |
| --- | --- |
| Actual source advertisement, TIDs, UASID and raw fields in the retained R34 file | **CONFIRMED** at the recorded source/session scope. |
| Original R34 A7 values 0/1 and new R35 A7values0/0 | **CONFIRMED at their distinct sessions.** R34's original0/1remain ignored in that file; corrected replay accepts0/1. The actual new R35report independently accepts0/0, with numeric display confirmed by owner. |
| Generic cylinder 7/8 slots, A8/A9 | **Not advertised by this SRX report.** They are not established vehicle capabilities and must not be read as measured zeros. |
| No reply, negative reply, unavailable source or unknown scaling | Preserve the outcome/raw evidence; do not convert absence into zero or invent units/meaning. |
| A count of 1, raw maximum 65535 or comparison with an unrelated scan time | Does not establish a current misfire fault, engine pass/fail threshold or independently calibrated physical measurement. |
| Proprietary TCM/TFP definitions, programming, DTC clearing, actuation, arbitrary module coverage | **Outside the accepted capability claims.** No extension or vehicle operation is authorized by this record. |
| Lossless capture, silent/no-ACK CAN, universal provider/vehicle support, autosave/crash recovery, recovery of evicted rows | **Not established capabilities.** |
| Exact underlying cause of the original late A7 delivery; OEM timing compliance; all future timing behavior | **UNVERIFIED.** No speculative root cause is promoted to confirmed. |

[Original actual Mode06 evidence and primary-reference applicability](R34_ACTUAL_MODE06_QUALIFICATION_2026-12-01.md) retains the exact bytes, references and limitations. No new research claim, calibration-ID read, cylinder actuation or vehicle test is made here.

## 3. Exact accepted builds and recovery anchors

Keep every package's supporting files together. A fresh rebuild is a different artifact and must never be labelled as an accepted historical build.

| Role | Exact package | ZIP SHA-256 |
| --- | --- | --- |
| Latest software and focused physical acceptance, R35 | `preserved-builds/j2534diag/vR35/J2534Diag-R35-Windows.zip`, 1,936,966 bytes | `1cc15d677bb6bb1226bb76fae256def6b63490f536ee5773cc4cb9798eecb38d` |
| Known physical managed/scalar/report fallback, R34 | `preserved-builds/j2534diag/vR34/J2534Diag-R34-Windows.zip`, 1,939,174 bytes | `6c88b776c46c04f943186f075b5a5437c8284f4fa750dca3fcc940a487cfb0f1` |
| Earlier physically demonstrated R33 | `preserved-builds/j2534diag/vR33/J2534Diag-R33-Windows.zip`, 1,937,840 bytes | `bf35c8db12c83252ef8d584df1950e47595c2fab5cf7da6a7f64c15b35a1363a` |
| Older owner fallback, R30 | `preserved-builds/j2534diag/vR30/J2534Diag-R30-Windows.zip`, 1,901,701 bytes | `fb0f81ff5549ddab9796643e5e45fabb53f02de17af3ff1c72d3fca64a6ec015` |

R35 EXE SHA-256: `0eb743fb209b56a022b5fdc2c470cc961d258c3204ae7c3964579000be20f760`.
R34 EXE SHA-256: `bd05d07bd7fa261e0808157ec8114504c4eb9c4a9a0bae01322a070388bb14d7`.

Current master retains R30–R35. Original preservation commits R34 `4ea009be0e242af371a8a40739f957a38737ef49` and R35 `22f5ac771558e3d1cbd597507fbf4fa6ce647a96` reached master through PR #32 merge `4ffb4d7813328959c081eac9af6a55c0b4592e35`. Cumulative PR #31 integrated the accepted R33 source/history at `3173542719954b687401c95cb79a7a7c6c2cfda1`.

Bullet 5's [permanent reconciliation audit](evidence/BULLET5_DEFECT_AUDIT_2026-12-02.json) verifies exact ZIP/EXE hashes, CRC, unchanged fallback trees, retained Windows evidence and preservation ancestry. No unchanged artifact is rebuilt or retested for this record. Git preservation is verified; refreshed external mirrors or a new disconnected backup are not claimed.

## 4. Practical use

No installation, launch, screenshot or scan is requested now. These are the operating instructions when the owner chooses to use the retained tool.

**Offline review:**

1. On the Windows laptop with .NET Framework 4.8.1, use a complete extracted accepted package and launch `J2534Diag.exe` disconnected. Development/build tools are not needed to run it.
2. For this application's scalar Schema2 CSV, choose **Saved session → Open saved session…**. Inspect source records, filters/search and full selected-record details.
3. For a `.mode6.json` file, choose **Misfire Monitor → Open Mode06 report…** while disconnected. It opens a separate offline viewer.
4. Preserve original recordings unchanged. Synthetic examples are demonstrations; an example's older recorded exporter does not identify the running app. Use the opened file's SHA-256 to identify its exact bytes.
5. R34's standalone byte/value verifier is also retained at `tools/verify_scalar_report.py` in the repository. It can check retained Mode01 evidence; legacy missing bytes remain INCOMPLETE and UDS mappings are not silently promoted.

**Connection-mode reference for separately authorized use:**

- **ArtiDiag RLink** is a registered provider name, not the application name. The recorded selected driver is TOPDON VCI J2534 Driver V1.17, AMD64, `C:\Program Files (x86)\TOPDON\ArtiDiagVci\PassThru464.dll`; SHA-256 `0f72cc582305d358aa935ff5fca7264bfebbae7636891f24755bc0fcbdf12b95`. Static file/registration identity and functional behavior were verified; a fresh loaded-module enumeration is not claimed.
- The demonstrated vehicle workflow used **Original J2534-Sharp receiver**, 11-bit CAN/500 kbps and explicit active diagnostics. Active Connect can send VIN requests; selecting Fuel Trims can start Mode01 polling and selecting Misfire Monitor can start bounded Mode06 discovery.
- Capture-only suppresses application diagnostic requests, but does not establish electrical listen-only/no-ACK behavior. Native mode prepares the selected DLL and opens it later at CAN Listener Start; it is a distinct optional path.
- To end an ordinary session, stop the current reader/poller by the application's normal navigation/stop workflow, Disconnect, then export the retained report as applicable. Scalar exports preserve the final disconnect outcome; Mode06 Schema1 does not contain that field.
- **Clear Charts** clears local chart history, not vehicle DTCs or adaptation.

These reference instructions grant no new vehicle access and do not repeat the accepted owner procedure.

## 5. Save failure, shutdown and recovery

When closing, the application stops readers and checks retained ownership. Follow its save/discard/cancel prompts. Cancel keeps the connection, although readers may already be stopped. With scalar save requested, choose a destination first; cancelling that destination leaves the connection alone. Successful disconnect is recorded before scalar export.

If stopping or disconnecting fails, preserve the application, in-memory report and error evidence. Do not treat a still-retained resource as a successful release. If save fails after successful disconnect, the report remains available for retry/export, reconnect controls refresh, and export retry must not perform another disconnect. Closing without saving discards in-memory evidence; process crash/autosave recovery is not guaranteed.

**Recovery when actually needed:**

1. Retrieve the exact chosen ZIP and adjacent `SHA256SUMS.txt` from its `preserved-builds/j2534diag/vRxx/` folder in master or the recorded immutable preservation history.
2. Verify the ZIP against the exact identity above before use. Extract into its own new version directory, keeping dependencies/supporting files together; do not overwrite a running or previously accepted application.
3. Verify the extracted EXE against its recorded identity. A matching ZIP supplies the recorded package contents; file identity does not itself prove a live provider/vehicle test.
4. Begin recovery disconnected and open an existing saved report if needed. Using the known physical fallback does not require rebuilding, relabelling an artifact or repeating a scan.
5. Preserve any real failure's original report/error, executable identity and conditions before selecting a narrow next investigation.

The complete recovery rule is [BUILD_PRESERVATION.md](BUILD_PRESERVATION.md). No new recovery drill, owner command or ZIP delivery is demanded by this closeout.

## 6. Original six-item checklist disposition

| Original item | Final disposition |
| --- | --- |
| 1. Source integration | **COMPLETE:** reviewed source/history and accepted artifacts are on master through PRs #31/#32. The 29 historical Draft PRs were closed as superseded/incorporated; their descriptions, discussion, branches and history remain preserved. Current open PR count is zero; no 29 separate runtime merges were required. Five historical test branches and legacy maintenance-only commits remain separately preserved. No branch deletion is needed for accepted recoverability. |
| 2. Exact installed-driver compatibility | **COMPLETE at the demonstrated scope:** exact R35 running EXE plus actual correct-VIN managed Mode06 replies, stop/disconnect/export and owner no-error observation now supplement R33/R34 evidence. Other receivers/drivers/configurations are outside those results. |
| 3. Actual scalar qualification | **COMPLETE at the recorded six-channel scope:** original response/value agreement for 681 actual R34 observations plus retained R33 display evidence and offline freshness/zero/source tests. No sensor-calibration or universal-throughput claim. |
| 4. Truthful Mode06 capabilities | **COMPLETE at the recorded installed advertisement/raw-definition/reference, offline boundary and actual R35 scope.** All12actual R35result fields match original bytes; cylinder6display is owner-confirmed. A8/A9 remain unsupported here; unknown meanings stay raw/unverified. No instantaneous cylinder-fault claim. |
| 5. Demonstrated defects | **COMPLETE:** missing scalar bytes corrected in R34; early A7 request retirement corrected in R35. Retained validations and exact artifacts verified; no additional demonstrated blocker found. |
| 6. Practical final acceptance | **COMPLETE for the agreed documented capabilities and limits:** current acceptance now includes actual R35 original-file/owner-display/stop/disconnect evidence, exact builds, supported/unsupported/experimental meanings, usage and recovery. |

This closes the **original six-item practical acceptance workstream for the documented capabilities and limits**, now including the previously missing actual R35 managed Mode06/report/stop/disconnect gate. Earlier R33/R34 evidence remains valid. This does not establish universal diagnostic accuracy, every optional/native receiver, all future timing, independent sensor calibration or mechanical repair. No additional scan, build or owner action is required for this gate.

The retained limitations are part of acceptance, not concealed successes. A newly observed material defect can reopen its affected criterion with preserved evidence and the smallest relevant verification. Additional features, broader native/driver qualification or a new physical R35 test require their own explicit scope; they are not silently added to this closeout.


Owner observation clarification, December 3: cylinder 6 never changed during the check. The actual report contains one A7 request and one accepted pair of returned values, 0/0, retained after Snapshot finished. This is a single bounded reporting-period snapshot, not continuous live-counter polling; changing cylinder 6 values were not observed or claimed. This observation does not negate receipt/display/export acceptance and does not by itself establish a new defect.