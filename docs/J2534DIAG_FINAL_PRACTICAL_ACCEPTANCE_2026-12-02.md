# J2534Diag — final practical acceptance record

December 2, 2026 Eastern. Owner: **Part 4 — Analyze J2534Diag**, within the 2012 Cadillac SRX project. Vehicle: 2012 Cadillac SRX Performance Collection AWD, 3.6 L V6. This independent utility remains separate from OneApp, Vgate, GenericDiagnosticTool and GM ECU Simulator.

**Original bullet 6 documentation is complete:** the accepted software, supported capabilities, limits, usage and recovery are reconciled here. **Final operational acceptance of R35 remains unverified; unconditional project closure is not established.** This is the current acceptance authority; older readiness documents describe their dated milestones.

**Decision: ACCEPTED for the finite independent Windows preview capabilities below.** R35 is the latest software-accepted correction. R34 remains the known physical fallback for its demonstrated managed/scalar/report workflow, with its original Mode06 A7 timing limitation retained. R33 supplies earlier exact driver/connection/display/lifecycle evidence. There is no new physical R35 session and no claim that one build was physically tested in every capability or failure condition.

Reviewed master: `a7afbcfaade65d1182338ac005bfce03ce191232`. Runtime source remains `51099eedba853f7680d4e2274322347872fbe0d2`. No application code, executable, package, suite, hosted build or vehicle operation is created by this acceptance record.

## Acceptance correction — December 2, 2026 Eastern

The statement that all six original remaining-work items were fully closed overstated final-build vehicle acceptance. **The acceptance-document deliverable is complete; final operational acceptance of R35 is not established.** Exact R33/R34 managed driver/SRX/scalar/lifecycle evidence remains confirmed, as do installed Mode06 support/raw/reference findings and the preserved R35 offline correction. They are not a physical test of R35.

If R35 is the final build intended for vehicle use, the remaining discriminator is a narrowly scoped real R35 workflow on the existing driver/SRX configuration, retaining its report and actual stop/disconnect outcome and checking corrected Mode06 behavior. Reuse established driver identities, formulas, original response findings and software suites; do not automatically repeat them. This record does not order, perform or claim a new scan.

Original items: 1 source integration confirmed; 2 confirmed for R33/R34, final R35 operation unverified; 3 confirmed at the actual recorded six-channel scope; 4 installed support/returned fields/reference meanings established, R35 corrected vehicle behavior unverified; 5 demonstrated software corrections accepted/preserved, field outcome unverified; 6 documentation completed, unconditional final-project closure not established. Unsupported/experimental meanings stay explicit. Administrative PR closure is separate.

## 1. Accepted capabilities and evidence classes

**CONFIRMED** means supported by the identified evidence and conditions. Software tests, owner-PC observations and actual vehicle records are distinguished below. A field read from a saved report is not independent authentication of its producer or physical accuracy.

| Capability | Verified software behavior | Verified owner-PC/RLink/SRX evidence | Accepted boundary |
| --- | --- | --- | --- |
| Managed active connection and lifecycle | Exclusive receive ownership, stop/join, cleanup, final-outcome reporting and retained-failure recovery have their recorded offline coverage. | Exact accepted R33 EXE, selected TOPDON V1.17 x64 DLL identity, correct-VIN connection, scalar reception and successful stop/disconnect/export were observed. Actual R34 recording additionally verifies its stop/disconnect/export order. | Demonstrated R33/R34 managed configuration. R35 physical execution and an independently enumerated loaded vendor DLL module are not established. |
| Six standard Mode01 channels | RPM, STFT/LTFT banks 1/2 and throttle formulas; responder separation; freshness, unknown/stopped/stale and genuine zero; disabled prerequisites and bounded chart history have accepted coverage. R33 sustained suite: 7,200 synthetic accepted observations. | R33 screenshot/report supplied all six channels. Actual R34 original response bytes match all 681 exported values, with six PID counts 114/114/114/113/113/113. | A bounded actual observation period, not independent sensor calibration, infinite-duration throughput or lossless raw-bus capture. |
| Scalar CSV evidence and offline review | Sixteen-column Schema2, original response bytes/RxStatus in observation Details, counters, errors and final disconnect outcome; strict read-only Saved session viewer. R29 parser/UI acceptance and R34 raw verification are retained. | Actual R34 has one Pending/Succeeded disconnect pair after StopCompleted and before export, with Succeeded/Stopped metadata. Owner-PC synthetic example opening verified the viewer at its recorded build. | Saved observations are UI-accepted/bounded; dropped/coalesced/evicted detail is not reconstructed. Recorded exporter/VIN/hash fields are claims; file SHA identifies opened bytes. |
| Mode06 advertised discovery and raw reporting | Bounded same-responder advertisement chain, implemented/enabled result gating, raw/TID/UASID/min/max retention, negative/timeout/ignored evidence and guarded sessions. R31 discovery and R32 report/viewer checks apply to unchanged paths. | Actual R34 source 0x7E8 advertises A2–A7, not A8/A9, and retains complete two-record replies for all six. R34 accepted A2–A6 and preserved A7 as late/ignored. | Source address alone is not ECU identity. Requests in the report are scheduled-send claims; replies are the corroborating receive evidence. |
| Corrected Mode06 result acceptance | Exact-R34 witness reproduced the late boundary. R35 result wait 500 ms, availability 300 ms; Windows 46797585827 passed 49 model +34 actual production UI/export checks. All 12 original result records match original payloads in corrected replay. | Original R34 actual payloads supply the six-cylinder evidence; no physical R35 result is claimed. | Reconstructed logical timing, not an original monotonic/bus trace. Bounded app policy after Send; blocked native calls are not preempted. |
| CAN Listener capture/import and integrity | Managed/direct-native receive paths, disk/memory accounting, source provenance, rejection/overflow handling, stop/retained-owner recovery and six-column offline import have their existing scoped tests and historical capture records. | Historical native recordings retain their original build/conditions. They are not a fresh current R35 native-driver acceptance. | Optional receiver path remains experimentally qualified. No whole-bus losslessness, hardware-timestamp timebase, electrical silence or every-driver compatibility claim. |
| Close/save/disconnect and retry | R28 baseline, real native dialog and failure-recovery suites verify destination-before-disconnect, Cancel retaining connection, failure retaining report/resources, final disconnect before scalar export, save retry without a second disconnect and reconnect-control refresh. | Actual R33/R34 manual stop/disconnect/export verifies its recorded success path. | Injected failures and native dialog coverage are offline evidence, not a newly observed physical driver refusal. |

Sources: [R33 readiness/evidence map](J2534DIAG_R33_RELEASE_READINESS_2026-11-29.md), [R33 physical acceptance](R33_OWNER_PHYSICAL_SCALAR_ACCEPTANCE_2026-12-01.md), [R34 physical raw acceptance](R34_OWNER_PHYSICAL_RAW_ACCEPTANCE_2026-12-01.md), [R28 close ordering](R28_FINAL_DISCONNECT_CLOSE.md), [R28 failure dialogs](R28_FAILURE_DIALOG_COMPLETION_2026-11-27.md), [R29 saved review](R29_SAVED_SESSION_REVIEW.md), [R31 discovery](R31_MODE06_DISCOVERY_2026-11-28.md), [R32 report](R32_MODE06_REPORT_2026-11-29.md), [R35 acceptance](R35_MODE06_RESULT_TIMING_CORRECTION_2026-12-01.md), and [current defect ledger](BULLET5_DEMONSTRATED_DEFECT_CLOSEOUT_2026-12-02.md).

## 2. Mode06 meaning, unsupported functions and experimental interpretations

The actual installed report and previously checked applicable GM references corroborate A2–A7 as reference cylinders 1–6, TID 0B as driving-cycle EWMA/history and TID 0C as last/current driving-cycle count, with UASID 0x24 count scaling 1/bit. These are reporting-period results, not instantaneous live counters or a mechanical diagnosis. GM labels in the general-purpose UI remain reference/unverified labels, not a universal vehicle dictionary.

| Interpretation | Disposition |
| --- | --- |
| Actual source advertisement, TIDs, UASID and raw fields in the retained R34 file | **CONFIRMED** at the recorded source/session scope. |
| Original R34 A7 values 0/1 | **CONFIRMED retained raw evidence**, originally ignored; never relabelled accepted in that file. R35 offline replay accepts/displays/exports the same values. |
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
| Latest accepted software correction, R35 | `preserved-builds/j2534diag/vR35/J2534Diag-R35-Windows.zip`, 1,936,966 bytes | `1cc15d677bb6bb1226bb76fae256def6b63490f536ee5773cc4cb9798eecb38d` |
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
| 1. Source integration | **COMPLETE:** reviewed source/history and accepted artifacts are on master through PRs #31/#32. The 29 historical Draft PRs remain marked as archival/incorporated and open; closing those review records is optional administrative cleanup, not 29 missing runtime merges. Five historical test branches and legacy maintenance-only commits remain separately preserved. No branch deletion is needed for accepted recoverability. |
| 2. Exact installed-driver compatibility | **CONFIRMED for demonstrated R33/R34 managed operation. Final R35 vehicle operation remains UNVERIFIED.** Existing successful records do not constitute a physical test of R35. Other receivers/drivers/configurations are outside those results. |
| 3. Actual scalar qualification | **COMPLETE at the recorded six-channel scope:** original response/value agreement for 681 actual R34 observations plus retained R33 display evidence and offline freshness/zero/source tests. No sensor-calibration or universal-throughput claim. |
| 4. Truthful Mode06 capabilities | **COMPLETE at the recorded advertisement/raw-definition/reference and original-data-plus-corrected-replay scope.** Unsupported A8/A9, unknown interpretation and lack of a physical R35 session are explicit. No live instantaneous cylinder-fault claim. |
| 5. Demonstrated defects | **COMPLETE:** missing scalar bytes corrected in R34; early A7 request retirement corrected in R35. Retained validations and exact artifacts verified; no additional demonstrated blocker found. |
| 6. Practical final acceptance | **DOCUMENTATION COMPLETE; unconditional final-project acceptance NOT ESTABLISHED.** This record reconciles functions, evidence, meanings, identities, use and recovery, but does not supply the missing physical R35 result if R35 is the intended final vehicle build. |

This completes the **practical acceptance documentation**, not unconditional closure of the original six-item project objective. Existing software and R33/R34 physical acceptance remain valid at their scopes. R35 final operational qualification is still unverified. No open-ended feature expansion, calibration campaign, repeat full suite or whole-vehicle scan is implied by this distinction.

The retained limitations are part of acceptance, not concealed successes. A newly observed material defect can reopen its affected criterion with preserved evidence and the smallest relevant verification. Additional features, broader native/driver qualification or a new physical R35 test require their own explicit scope; they are not silently added to this closeout.
