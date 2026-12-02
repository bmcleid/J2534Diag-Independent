**Follow-up CLOSED the software gap:** [R35 accepted timing correction](R35_MODE06_RESULT_TIMING_CORRECTION_2026-12-01.md) reproduces exact R34 rejection and verifies all12original records through actual corrected gauges/export on Windows; exact passing package Git-preserved. Bullet4complete at the agreed original-data-plus-offline-correction scope; no new vehicle scan. R34's original late/ignored outcome below remains unchanged and historically valid.

# Actual R34 SRX Mode06 qualification — December1,2026 Eastern

**CONFIRMED:** installed-SRX source0x7E8 advertises all six reference misfire monitorsA2–A7; actual original payloads corroborate TIDs0B/0C/UASID24 for all six. R34 accepted ten result records for cylinders1–5. The complete cylinder6 payload arrived after its request window was retired and was preserved as IgnoredResponse. **Bullet4 is PARTIAL, not fully closed:** support/raw-definition evidence is now present; accepted all-six-cylinder display/timing qualification is not established. This is a response-window limitation, not a malformed file or proof of unsupported cylinder6.

## Original private evidence

R34-SRX-Mode06.mode6.json, Librarylibfile_9e5008e04b88819197210d41b1939a6d, **17,637bytes**, SHA256 `ca695ecd0d8c9488e1813b53d3d4d1fb80385543f3d669104d4475359b68ea7d`. Original attachment bytes parsed directly with duplicate-JSON-key rejection. FormatJ2534Diag.Mode06/Schema1;42ordered unique sequence rows; revision34 +8support-summary rows; discarded events0. [Derived independent audit](evidence/R34_ACTUAL_MODE06_AUDIT_2026-12-01.json). Full original report remains private, not copied into this public repository.

ExporterR34/sourcef87952d2eb1ee1564e266e86d0ad8dcb7c1662ff/EXEbd05d07bd7fa261e0808157ec8114504c4eb9c4a9a0bae01322a070388bb14d7, VIN3GYFNEE31CS519173, selected J2534-Sharp managed11-bit context; these recorded fields match the exact previously delivered/preserved R34. No new process/module hash enumeration is claimed. Session7ea0711e-43f2-4597-907f-99e0fa1094c5 starts December1 at21:14:33.975Eastern (December2 UTC); snapshot21:15:54.668Eastern. This record uses owner Eastern date, not host UTC date.

## Actual discovery and request validation

| Page | Original bitmap |
|---|---|
|00|CC000001|
|20|C0000C59|
|40|CC000001|
|60|00000001|
|80|00000001|
|A0|7E000000|

All six availability rows independently match their original46payload bytes, big-endian integer and same-source chain. Each prior page advertises the next; A0 ends the chain. A0=7E000000 advertisesA2–A7 and excludesA8/A9; all eight Support summary rows agree. The12recorded requests are exactly functional0600 on7DF, then directed0620/40/60/80/A0 and06A2/A3/A4/A5/A6/A7 on7E0, all corresponding response source7E8. Original12-byte CAN request construction checked. No unadvertised result request, A8/A9 request or extra sweep appears. Request rows alone are scheduled-send claims, but six actual availability payloads and six actual result payloads corroborate replies.

Events:4Status,12Request,6Availability,10Result,1NoResponse,1IgnoredResponse,8Support. No SendFailure or NegativeResponse event. These are recorded boundaries, not proof of bus losslessness or hardware timing compliance.

## Independently decoded reported values

| GM reference cylinder | MID | TID0B EWMA/history | TID0C last/current cycle | R34 disposition |
|---|---|---:|---:|---|
|1|A2|3|0|Both accepted|
|2|A3|0|0|Both accepted|
|3|A4|7|0|Both accepted|
|4|A5|0|0|Both accepted|
|5|A6|4|0|Both accepted|
|6|A7|0|1|Complete original reply retained as ignored/late; neither promoted to accepted Result|

All actual result payloads are complete19-byte46application payloads containing two nine-byte records. The ten Result rows independently match original MID/TID/UASID/raw value/min/max. Distinct accepted keys count10; UASID24hex throughout, raw limits0000/FFFF. The original ignored A7 payload `46A70B2400000000FFFFA70C2400010000FFFF` independently decodes to0B=0 and0C=1 with the same scaling/limits. It is genuine retained source evidence, but is **not** an accepted gauge observation. Do not label it absent, unsupported, accepted zero, a passing diagnosis or an accepted six-cylinder snapshot.

GM primary reference rechecked: https://gsi.ext.gm.com/gmspo/mode6/pdf/GM%20CAN%20mode%20%2406%20data%20final_dm.pdf , pages28–30 (GM GMLAN rev4): A2–A7 reference cylinder1–6;0B EWMA of driving-cycle history;0C last/current driving-cycle count;24 count scaling1/bit. Prior exact2012SRX LFX/VIN3→12OBDG05B application review is reused. Reference footnotes for older engines, hybrids and later calculated results remain application-specific, not assumed for this2012nonhybrid. Exact installed fields now observed match the reference, but no independent physical cylinder test, calibration-ID read or mechanical diagnosis was performed. A count1 does not establish a current misfire fault; raw max65535 is not interpreted as an engine pass/fail threshold. Mode06 reporting-period results are not instantaneous counters.

## Why cylinder6 stayed outside accepted results

Original row30 schedules A7 at21:14:38.3857501Eastern. Row31 records NoResponse at21:14:38.7920527. Row32 retains the complete A7payload at21:14:38.8018203 with MonitorId=null in the IgnoredResponse wrapper. The recorded wall-clock intervals are approximately406.303ms request→NoResponse,416.070ms request→ignored reply and9.768ms NoResponse→ignored reply. These UTC differences are report timestamps, not bus/driver hardware latency measurements or monotonic timeout certification.

Inspected unchanged Mode6DiscoverySession.Exchange at sourcef87952d/owner branch2895678: after the300ms application wait it records NoResponse, then clears _pending in finally before its50ms request gap. Accept rejects when _pending is null and records the original payload with null current MonitorId. Report order and wrapper fields exactly corroborate this request-retirement path. Snapshot-finished status follows at21:14:38.8607704. This confirms the rejection boundary. It does **not** establish whether ECU processing, flow-control/reassembly, driver delivery, sender blocking or host scheduling caused the complete payload to reach that boundary late. No OEM timeout violation is alleged.

The existing conservative late-response policy prevents cross-request acceptance; it must not simply be bypassed or the ignored row relabelled as accepted. Any correction should be bounded and preserve request/source/generation checks and original evidence. The smallest next software gate is an offline replay of this retained A7payload around the real pending-window boundary, then the minimum timing-policy correction if justified. The saved payload supplies that discriminator; **no repeat vehicle scan or additional owner file is needed to investigate this software boundary**. No corrected runtime or successful replay is claimed in this report.

## Stop and completion status

A Stopped/prior-support-retained Status is recorded21:15:26.024Eastern and exported21:15:54.668. Mode06Schema1 has no final disconnect outcome field; user supplied no separate disconnect statement with this upload. Thus only the recorded stop is confirmed here, not a newly independently observed Mode06 disconnect. Prior bullets2/3 scalar/lifecycle acceptance remains CLOSED and is not reopened.

- Source/advertised monitor coverage: CONFIRMED forA2–A7;A8/A9notadvertised.
- Actual wire-format/TID/UASID/raw interpretation evidence: CONFIRMED, including the separately labelled ignoredA7payload.
- Accepted cylinder1–5 results: CONFIRMED ten records, original bytes match.
- Accepted cylinder6 results/full six-cylinder application qualification: NOT COMPLETE; late/window-retired response is the specific remaining issue.
- Bullet4 remains PARTIAL. Do not call all-six accepted or silently omit the late result. No new driver failure, malformed response or vehicle repair conclusion follows.

Owner/current handoff/shared records are updated from unread/pending-report to actual mixed-result evidence. Existing R34/R33/R30 packages and PR32Draft/unmerged retained. No source/runtime correction, new build/ZIP, test suite/CI run, provider/vehicle operation, clear/programming/actuation or merge occurred during this original-file analysis.
