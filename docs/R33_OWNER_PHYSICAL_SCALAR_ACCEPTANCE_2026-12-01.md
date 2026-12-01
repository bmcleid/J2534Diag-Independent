# R33 actual SRX live session and saved report — December 1, 2026 Eastern

**CONFIRMED:** the exact accepted R33 application completed the observed managed active connection/VIN/six-channel workflow, stopped its workers, recorded successful disconnect and exported the session with final outcomes included. This closes the previously pending CSV review. It does not establish raw-CAN losslessness, independent sensor accuracy, native-receiver compatibility or Mode06 applicability.

## Evidence and method

Original owner upload: R33-SRX-Live-20261201.csv, Librarylibfile_2cad67a53d5c81918d1fc96fefc14c2c, backingfile_0000000072f481f5b9ecf29595d7e622,1,599,389bytes. Full backing-file text was read in six non-overlapping line windows covering1–3568 and parsed as quoted CSV in JavaScript; all3567data rows have exactly16columns. Original header, quoted values, escaped quotes and source lines were retained. The normalized text plus expected Windows UTF8 BOM/CRLF/final newline reproduces the original reported byte count; the subsequent direct raw-byte check below independently verifies the original byte-stream SHA256.

Earlier reader failures were a route/access problem, not evidence of a corrupt or unreadable CSV. The direct backing-file reader succeeded. No owner PowerShell summary, re-upload or repeat scan was required. The earlier pending-file-read statements are superseded by this full read and audit.

Prior evidence retained: exact running-image path/on-disk R33 EXE hash, two provider registrations pointing to PassThru464.dll, TOPDON file metadataV1.17, DLLSHA2560f72cc582305d358aa935ff5fca7264bfebbae7636891f24755bc0fcbdf12b95 and PE machine0x8664. Connection screenshotlibfile_dad5d8d85d648191a47827ea9e3b1d89 shows Original J2534-Sharp receiver/active connection/correct VIN. Live display screenshotlibfile_f004b26efb348191890ff8be22219a47 shows six enabled channels, source0x7E8/Mode01 and1749accepted at that display refresh.

[Structured audit results](evidence/R33_OWNER_CSV_AUDIT_2026-12-01.json) retain counts, per-PID ranges/gaps, freshness transitions, stop/disconnect rows, screenshot correlation and checks. The raw CSV remains the owner's original private upload; it is not copied into public repository evidence.

## Identity and row reconciliation

Every3567row carries R33 /666e60440f4b /666e60440f4b5e7954ff7f15d0dcb421f0485d5e and EXESHA2563ddf628cd141b5a9dc08e014a791ca29cb3b73b56fcd38b4d2eeec2e68481dbb, matching accepted R33 and the owner's process-image file check. All3560session rows carry VIN3GYFNEE31CS519173. The export metadata and six summaries have the expected blank session/VIN context.

| Check | Result |
|---|---|
| Schema/header | Schema2, exact16columns |
| Data rows |3567 |
| Retained session rows |3560; plus one export metadata row and six PID summaries |
| Accepted observations |3527;3527unique session/source/PID/receipt-tick keys |
| Response sources | All observations0x7E8 / Mode01; address alone is not ECU identity |
| Eligible scalar frames |3528 =3527accepted +1inactive/generation discard |
| Coalesced/queue-capacity/UI/decode/report rejects |0/0/0/0/0 |
| Evicted rows |0 |
| Other ignored frames |3208NonScalarOrInvalidIgnored; this aggregate does not identify their individual causes |
| Reported session/worker/receive/cleanup errors | None in saved event/details rows |
| Final outcome |Stopped; DisconnectOutcome=Succeeded |

There are26State rows:12initial Unknown,8Stale and6Stopped. Other session events are one SessionStart, SourceSelected, SessionState, SessionStop and StopCompleted, plus exactly two Disconnect rows. Counts reconcile to the full file. No observations occur after the recorded stop. The1inactive/generation discard is explicitly accounted for. The aggregate does not timestamp or identify that frame; it is not an unaccounted observation or proof of vehicle-bus loss.

## Actual scalar reception

The session ran10:26:29.820–10:31:21.324Eastern (291.504seconds, about4minutes52seconds). First/last accepted observations fall within that interval.

| PID | Channel | Observations | Saved minimum | Saved maximum |
|---|---|---:|---:|---:|
|0C|RPM|588|626.75|1338.25|
|06|STFT bank1|588|-25%|3.125%|
|07|LTFT bank1|588|1.5625%|2.34375%|
|08|STFT bank2|588|-25%|0.78125%|
|09|LTFT bank2|588|5.46875%|7.03125%|
|11|Throttle|587|20%|34.117647058823529%|

All observations have Fresh state and recorded arrival-to-acceptance age0.113–232.963ms. Values are finite and respect the corresponding standard PID quantization:0.25rpm,0.78125percentage-point trims and100/255percentage-point throttle. Per-PID and global observation receipt ticks remain ordered; no duplicate observation keys. Thirty-eight genuine zero observations are present. Initial Unknown, all Stale and all Stopped state rows correctly leave Value blank.

All six screenshot readings match consecutive saved observations1746–1751 at10:28:49.746–10:28:50.125Eastern: throttle21.176470588235293, RPM711.5, STFT1-13.28125, LTFT1+2.34375, STFT2-19.53125, LTFT2+7.03125. Rounded gauge values match. The screenshot health label1749 is mid-window; do not falsely claim an atomic same-instant six-PID snapshot at exactly observation1749. The adjacent matching observation window explains the display/report relationship without inventing simultaneous measurements. Current visible history cells-10(bank1) and-12(bank2) are consistent with documented whole-percent chart truncation of the relevant combined trims; this is not a replay of every chart repaint.

## Freshness interruptions were recorded

The usual per-PID receipt interval was about0.478seconds. Maximum gaps ranged2.321–3.829seconds. Eight Stale transitions appear: RPM1,STFT1 1,LTFT1 2,STFT2 1,LTFT2 1,throttle2. Recorded stale ages are2079.492–2556.408ms, exceeding the app's2second policy; all stale values are blank. Counts match the per-PID summaries. The resulting later accepted observations are Fresh.

This is real evidence of brief reception/update gaps, not uninterrupted polling. Their cause is unconfirmed: the CSV alone cannot distinguish ECU response timing, driver buffering/scheduling, host load or request timing. No driver failure or malformed-frame cause is inferred from the gap or ignored-frame aggregate. A repeat scan is not requested to label a cause.

## Stop, disconnect and export

| Eastern time | Recorded event |
|---|---|
|10:31:21.324|SessionState Stopped; six Stopped states; SessionStop |
|10:31:21.480|StopCompleted: workers joined, filters cleared, receive ownership released |
|10:31:30.233|Disconnect Pending |
|10:31:30.605|Disconnect Succeeded |
|10:32:27.297|ExportMetadata: DisconnectOutcome=Succeeded, SessionState=Stopped |

Exactly one Pending/Succeeded pair is present. Both follow StopCompleted and precede export. No duplicate disconnect, failed outcome or post-stop observation appears. This confirms that this saved physical session includes the final outcome, the defect corrected after R27. It is an actual explicit-stop/manual-disconnect/export observation, not a new physical close-time save-failure/refusal test.

## Remaining-objective disposition

- **Bullet2, tested managed compatibility workflow: CONFIRMED.** Exact accepted R33 image/file identity, selected registered TOPDONV1.17x64 library, actual correct-VIN connection, scalar reception, stop, reported successful disconnect and export are corroborated. The actual loaded DLL module path was not independently enumerated; static registration/file identity and functional behavior establish the tested configuration, not every receiver/device/version.
- **Bullet3, actual six-channel operation and display/report consistency: CONFIRMED at this scope.** All six supplied data, screenshot values match saved observations, counts/freshness/zero/stopped state handling and retention reconcile. **Independent current raw-response or physical-sensor/calibration accuracy remains UNVERIFIED** because this scalar CSV contains decoded UI observations, not raw CAN payloads or independent reference measurements. Do not promote this bounded result into universal diagnostic accuracy or declare that separate comparison complete.
- Mode06 interpretation, native receiver qualification, proprietary TCM/TFP decoding and vehicle mechanical diagnosis are outside this session. No clear/programming/actuation or other scanner/vehicle test is requested. No new build, ZIP, CI run or regression suite was needed.

Owner can keep the vehicle off and application disconnected. No further command, re-upload or scan is needed for this report review. Earlier pending CSV-validation status is closed; remaining limits above are preserved.


## Synchronization receipt and continuity

Owner acceptance/audit/current qualification/handoff committed16273ac30c373bf81f7821574c2489128ca1abd9 and all four files read back. Canonical registry674ea9da4193ec7a63c204b4b643f90943ea10c3 and cross-track4fa121b089b7f525dab01cedb3137e43d4504b28 contain the exact actual-session closure entry and were read back. All six file-read windows reference identical backingfile_0000000072f481f5b9ecf29595d7e622/3568lines. Historical synchronization note: Shared Index replacement was initially deferred atversion321; the completed321→322 replacement/readback below supersedes that pending state. The canonical records and this owner acceptance supersede any older Index statement that the CSV remains unread. Future synchronization should append this verified closure to the same Index identity without asking the owner for new data or repeating the session.

The immediate file-analysis request is complete; no more PowerShell output, re-upload or vehicle scan needed. Independent raw-payload/sensor/calibration accuracy remains a separate unverified boundary, not an unread-file failure.


## Exact original CSV byte identity — December 1, 2026

Owner Windows PowerShell independently reports CSV SHA256 `4435b44b51618099768cf4eaba736980e360359e85a612f30029237bd770798c` at `C:\Users\bmcle\OneDrive\Desktop\SRX RLink Project\J2534Diag-R33-Windows\R33-SRX-Live-20261201.csv`. Its3567row/event totals,3527observations, all six PID summaries, finalPending/Succeeded pair, export metadata and first observation exactly match the full-file analysis above. Direct Python read of the original uploaded attachment now independently computes the SAME SHA256 and1599389bytes, parses16columns/3567rows/3527observations and reproduces every event count. Thus the uploaded bytes match the owner's saved file; the earlier missing raw-byte hash limitation is closed. No new scanner/vehicle operation or repeated software test was needed.

Deferred Shared Index synchronization is complete at the same identity, guarded321→322; final readback receipt follows. No additional owner commands, uploads or scan required.


## Final raw-byte identity and synchronization receipt

Independent raw-upload SHA256 equals owner Windows file SHA2564435b44b51618099768cf4eaba736980e360359e85a612f30029237bd770798c; original1599389bytes and all3567rows/event totals/3527observations independently parsed locally. Owner/current qualification/handoff/JSON updatee6907e62cf7facf2da6ded033348431d97206fb2 read back with exact hash. Canonical registryd30cd377dbcac84ec4498232039da8a3b99dbab3 and cross-track3efced2115a5f3db964e1fe67314365c68cac499 contain corroboration and were read back. SharedIndexsameIDlibfile_e6eb5452640c8191baf62dbcbb1cc5ed guarded321→322 replacement succeeded, local metadata applied and full actual-session closure/exact hash read back. The deferred Index and original-byte hash gaps are CLOSED. No new owner action or vehicle/software test needed; prior independent sensor/raw-payload/calibration limitations unchanged.
