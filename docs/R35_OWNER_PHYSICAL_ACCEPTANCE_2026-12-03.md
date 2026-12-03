# R35 actual owner-PC/RLink/SRX acceptance

**CONFIRMED: focused physical gate PASS.** Recorded December 2, 2026 Eastern; original files reviewed and owner display/error observation confirmed December 3. Part 4 — Analyze J2534Diag only.

The exact accepted R35 application received and exported all twelve advertised six-cylinder Mode06 result records, including both cylinder 6 zeros; Mode06 stopped, the final manager disconnect succeeded, and both original exports retain matching build identity and correct chronology. The owner directly confirmed **“Both showed values; no disconnect error.”** This supplies actual R35 evidence; it is not another synthetic replay.

[Machine-readable independent original-file audit](evidence/R35_OWNER_PHYSICAL_AUDIT_2026-12-03.json). Original reports remain private at the Library identities below; only this derived acceptance/audit is committed.

## Exact originals and executable identity

| Original owner file | Bytes | SHA-256 | Library identity |
| --- | ---: | --- | --- |
| J2534Diag-Mode06-20261202-144849.mode6.json | 17,618 | `42e928124d0bb534ba0c314ca3b62de16af4c4e45f142951bac8f77e4392e2fd` | `libfile_f4d837b3de7881919a703475f05d9891` |
| J2534Diag-R35-20261202-144940.csv | 3,880 | `5cd928f22cd23484d7072648e3e63a0807689ee03b9d85b0f4ae059453880fdd` | `libfile_f2f725130f908191a625c08e9a622b14` |

Original attachment bytes were read directly. JSON duplicate keys were rejected; all CSV records have exactly sixteen columns. Both reports identify R35/runtime source `51099eedba853f7680d4e2274322347872fbe0d2` and EXE SHA-256 `0eb743fb209b56a022b5fdc2c470cc961d258c3204ae7c3964579000be20f760`, matching the preceding owner PowerShell hash of the actual running image in the R35 directory. The Mode06 report matches this project's SRX VIN and J2534-Sharp managed 11-bit context.

The already established selected TOPDON V1.17 AMD64 driver configuration is reused; no changed driver is reported. This confirms actual operation of this R35 configuration, not an independent new loaded-vendor-module enumeration or every provider/receiver.

## Actual Mode06 evidence

Format J2534Diag.Mode06/Schema1; 42 ordered unique sequence rows, revision34 +8generated Support rows, discarded0. Events:4Status,12Request,6Availability,12Result,8Support. **No recorded NoResponse, IgnoredResponse, NegativeResponse or SendFailure.** All original availability/result fields are source0x7E8.

The six original availability bitmaps are00=CC000001,20=C0000C59,40=CC000001,60=00000001,80=00000001,A0=7E000000. Their original46payloads and advertised continuation chain match independently. A2–A7 are advertised; A8/A9 are not. Exactly twelve scheduled requests occur: six justified availability pages and six implemented result monitors. Initial0600 uses7DF; subsequent requests target7E0 for source7E8. Request records alone remain scheduled-send claims; actual replies corroborate receive behavior.

Each actual complete19-byte46result payload contains two nine-byte records. All twelve exported MID/TID/UASID/value/min/max fields independently match their original bytes. Keys are unique, TIDs0B/0C, UASID24, raw minimum0/maximum65535 throughout.

| GM reference cylinder | MID | TID0B EWMA/history | TID0C last/current cycle | R35 report disposition |
| --- | --- | ---: | ---: | --- |
| 1 | A2 | 2 | 0 | Both accepted |
| 2 | A3 | 0 | 1 | Both accepted |
| 3 | A4 | 6 | 7 | Both accepted |
| 4 | A5 | 0 | 1 | Both accepted |
| 5 | A6 | 4 | 9 | Both accepted |
| 6 | A7 | 0 | 0 | Both accepted; numeric display independently confirmed by owner |

Original A7 payload: `46A70B2400000000FFFFA70C2400000000FFFF`. Its zeros are genuine returned values, not missing data. The count values differ from the prior R34 session; a different reporting period/operation is not a byte/value defect. GM reference meanings/application qualifications remain as established in [the original installed-SRX review](R34_ACTUAL_MODE06_QUALIFICATION_2026-12-01.md). These are reporting-period fields, not instantaneous live cylinder counters, physical fault diagnoses or pass/fail thresholds.

First recorded request to Snapshot finished is5.7286388seconds. A7 recorded request-to-result UTC interval is35.8697ms. **This run did not recreate the old late >300ms boundary.** The accepted exact-R34 reproduction and R35 49model+34productionUI/export focused checks remain the evidence for that timing correction/expiry protections. The present files establish actual normal R35 operation, not a universal500ms/OEM timing guarantee. UTC deltas are report timestamps, not original bus/monotonic timing.

## Actual stop, disconnect and exports — Eastern

| Time on December 2 | Evidence |
| --- | --- |
| 14:47:29.1317858 | Mode06 session started |
| 14:47:29.2466295 | First availability request recorded |
| 14:47:34.9752683 | Snapshot finished |
| 14:48:11.6767695 | Stopped; prior support/results retained |
| 14:48:13.0751841 | Final Disconnect Pending |
| 14:48:13.4413141 | Final Disconnect Succeeded |
| 14:49:21.7828457 | Mode06 export snapshot |
| 14:49:46.8989900 | Lifecycle CSV ExportMetadata; DisconnectOutcome=Succeeded |

No Mode06 request/result follows the recorded stop. The owner confirmed no disconnect error. Mode06 Schema1 does not itself contain disconnect outcome; the separate event-only CSV provides it.

The CSV has11data rows:1ExportMetadata,4Disconnect,6PidSummary. It deliberately contains **zero scalar observations** and no SessionStart/StopCompleted/SessionStop. MetadataRetainedRows4,DiscardedOldestRows0,SessionStateIdle; all scalar counters/summaries0. Blank session/VIN and Not started context on disconnect rows are expected because scalar polling was intentionally not started. They are not evidence of a failed scalar test, missing Mode06 VIN or a new scalar session.

An additional Pending/Succeeded pair at14:46:52.6170797/14:46:53.1679883 occurs **before** this Mode06 session. It remains retained and its trigger is unassigned. Source inspection shows manager Disconnect reports Pending/Succeeded even when nullable cleanup can be a no-op; these rows do not independently establish a prior physical connection or the reason for the earlier call. There is exactly **one** post-Mode06-stop Pending/Succeeded pair, before both exports. Do not call the entire CSV a single-pair file or invent duplicate final disconnects.

Export filenames are not treated as export timestamps; report SnapshotUtc/metadata fields establish the order. The two formats have different session context; no shared cross-report session identifier is invented.

## Acceptance disposition

1. Source integration/recoverable history and accepted builds remain confirmed through PR31/32. The29superseded Draft PRs are closed, original branches/history retained; no new merge is needed.
2. Exact R35 running image plus actual managed source/VIN replies and stop/disconnect/export now establish this owner-PC/RLink/SRX workflow. Prior driver/registration evidence is reused with its stated limits.
3. Prior R33 display and681/681actual R34 scalar byte/value acceptance remains valid; no new scalar scan was needed.
4. Actual R35 now accepts both fields for all six advertised installed monitors and the owner confirms cylinder6display; unsupported/reference interpretation limits remain explicit.
5. Demonstrated defects remain corrected and preserved. Current R35 physical behavior corroborates the working result path; exact late-boundary behavior retains its prior focused software evidence. No new blocker was established.
6. The [current final acceptance record](J2534DIAG_FINAL_PRACTICAL_ACCEPTANCE_2026-12-02.md) can now close the original six-item practical workstream for its documented capabilities, based on actual R35 evidence rather than documentation alone.

**R35 is accepted for the demonstrated managed Mode06/report/stop/disconnect workflow as well as its prior software scope.** Retain R34/R33/R30 as historical fallbacks. Exact R35 ZIP remains1,936,966bytes/SHA256 `1cc15d677bb6bb1226bb76fae256def6b63490f536ee5773cc4cb9798eecb38d`; original literal preservation script/push already succeeded in `22f5ac771558e3d1cbd597507fbf4fa6ce647a96` and reached master through PR32. This is expanded evidence for the same exact accepted build, not a new build requiring a duplicate preservation/version.

No new scan, executable/ZIP, test suite, Actions run, driver command, provider call, DTC clear, programming, actuation, branch merge/deletion or sibling runtime work was performed for this analysis. Native-receiver compatibility, lossless/no-ACK capture, all future timing behavior, independent sensor calibration, proprietary TCM/TFP and mechanical diagnosis remain outside established claims. No further owner command, screenshot, upload, repeated scan or build is needed to close this focused gate.
