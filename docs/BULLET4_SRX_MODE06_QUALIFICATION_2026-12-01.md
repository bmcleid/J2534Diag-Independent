**Follow-up CLOSED the software gap:** [R35 accepted timing correction](R35_MODE06_RESULT_TIMING_CORRECTION_2026-12-01.md) reproduces exact R34 rejection and verifies all12original records through actual corrected gauges/export on Windows; exact passing package Git-preserved. Bullet4complete at the agreed original-data-plus-offline-correction scope; no new vehicle scan. R34's original late/ignored outcome below remains unchanged and historically valid.

**Actual report received and reviewed:** [December1 actual Mode06 qualification](R34_ACTUAL_MODE06_QUALIFICATION_2026-12-01.md). Allsix monitors advertised and complete original payloads retained, but R34 accepts only cylinders1–5; cylinder6reply arrives after request retirement and remains ignored. Bullet4PARTIAL; not an unread-file problem. Offline boundary investigation is the next software gate; no repeat scan requested. Pending-upload text below is historical.

# Bullet4 — installed SRX Mode06 qualification, December1,2026 Eastern

**Status: source/primary-reference review complete; actual installed-SRX Mode06 report is still pending. Bullet4 is not yet complete.** Owner explicitly requested completing bullet4 after closing bullets2and3. This is Part4 Analyze J2534Diag only, using the already accepted/preserved R34; no new executable or repeated scalar test.

## Evidence reused and remaining discriminator

Bullets2/3 actual R33/R34 connection, six scalar channels, raw-response/value equality, stop/disconnect/export are CLOSED. The R34 uploaded CSV contains only Mode01 scalar observations, not Mode06 advertisement/results. The current owner records and targeted Library searches did not locate an actual installed-SRX .mode6.json report; previously accepted R32 example/report screenshots are explicitly synthetic and cannot supply this qualification. Existing R30 corrected parsing/UI, R31 discovery102checks and R32 report/model/UI acceptance are reused; none rerun.

Source at feature/scalar-raw-evidence head7fbd1aec9e449229126794f0bcb1269e77b9d6b3 was inspected. Accepted R34 runtimef87952d2eb1ee1564e266e86d0ad8dcb7c1662ff, EXEbd05d07bd7fa261e0808157ec8114504c4eb9c4a9a0bae01322a070388bb14d7. Its Mode06 discovery/parser/report/UI source is unchanged by R34 scalar evidence correction. Existing package is sufficient; no rebuild/ZIP/Actions/driver identity repeat. PR32 remains Draft/unmerged; no merge requested.

## GM primary references, checked December1

- GM 2012 Engine/Transmission Diagnostic Parameter File Matrix, page2: SRX3.6L LFX/VINengine3 is assigned12OBDG05B. VIN3GYFNEE31CS519173 agrees. https://gsi.ext.gm.com/gmspo/mode6/pdf/2012/2012_OBD_GROUP_SUMMARY.pdf
- GM GMLAN Mode06 reference rev4, pages28–30: MIDsA2–A7 correspond to reference cylinders1–6, TID0B is EWMA over driving cycles and TID0C last/current driving-cycle count, UASID24 one count/bit. These are reporting-period results, not instantaneous live counters. Manufacturer footnotes distinguish older2005scaling,2007cylinder ordering, hybrid and later calculated results; none is automatically applied to this nonhybrid2012SRX. https://gsi.ext.gm.com/gmspo/mode6/pdf/GM%20CAN%20mode%20%2406%20data%20final_dm.pdf
- The linked2012engine diagnostic PDF could not be reopened with the web reader in this review. Prior owner record preserves its P0300 review. This failure does not erase the accessible GM application matrix/reference or prove installed-calibration support. No inaccessible-source claim is newly asserted.
- Exact installed support/TID/scaling remain unconfirmed until actual replies arrive. No sensor diagnosis, test-limit pass/fail, cylinder fault, current fault count or calibration-specific exception inferred now.

## Actual application request and evidence boundary

Mode6DiscoverySession.Run performs one functional0600 availability request; follows same-responder advertised continuation pages with directed0620/40/60/80/A0/C0/E0 only when each next-page bit is present; then requests only enabled implemented advertised monitor MIDs at the same responder. The feature does not sweep arbitrary MIDs/TIDs. Disable both reference cards for cylinders7/8 while disconnected, leaving the six-cylinder A2–A7 candidates enabled. This avoids unnecessary A8/A9 result requests.

Actual source: Mode6Request.ToCanFrame uses 11-bit functional7DF discovery and responder-minus8 directed routing. For normal response7E8, directed requests go7E0. Mode6Response validates received source/status; shared ISO-TP reassembly and actual first-frame gating precede full46 payload parsing; nine-byte result records retain MID/TID/UASID/value/min/max. Positive availability is not a measurement. Unknown/malformed/negative/missing results remain separate from zero. Existing application bounds are300msresponse window,50msrequest gap,128maximum requests and30seconds scheduling cap. A blocked provider call cannot be forcibly preempted by that cap.

Mode6Report retains source bitmaps, complete accepted application payloads, raw result/limit fields, request outcomes, build/EXE/VIN context and stopped status. This already supplies the raw evidence required here; no scalar CSV change or second recorder is needed. It is a separate Schema1 .mode6.json report, not FuelTrims CSV; it does NOT include the scalar final-disconnect event schema. Successful manual disconnect should therefore also be owner-reported, not inferred from absent JSON rows.

## One minimum owner-PC session, authorized by the current instruction

1. Use the existing extracted R34; leave other scanner apps closed and start disconnected. In Misfire Monitor, leave cylinder1–6 entries enabled and disable both entries for cylinder7 and8. Return to Vehicle before connecting.
2. With SRX stationary in Park, engine idling outdoors, connect using the same Artidiag RLink / Original J2534-Sharp receiver / active diagnostics /11-bit500kbps setup. No FuelTrims step or old identity commands.
3. Select Misfire Monitor once. Wait for Snapshot finished, Discovery finished or No discovery response; allow up to30seconds. Do not leave/re-enter to repeat. This is one existing supported-query snapshot, not a drive cycle, throttle test or actuation.
4. Select Vehicle to stop Mode06 workers, then Disconnect once. If stop/disconnect fails, retain app/evidence and report the actual message; do not kill/reconnect/retry.
5. After successful disconnect, engine off; return to Misfire Monitor while disconnected and choose Export Mode06 report. No channel means returning cannot restart diagnostics. Save R34-SRX-Mode06.mode6.json and attach that original report, with whether Disconnect displayed an error. No new screenshot or scalar recording required.

The owner-PC/vehicle result is necessary: this executor cannot produce actual SRX responses. Do not mark bullet4 complete from this preparation or reuse synthetic examples as physical evidence.

## Acceptance after the report arrives

Read original bytes and SHA; verify format/schema, exact build/EXE/VIN/context, source-specific availability chain/bit ordering, only justified directed result requests, record widths/TID/UASID/raw-value/min/max equality with original46payloads, zero vs missing/negative/unknown, request/evidence bounds and reported stop/cleanup. Compare observed A2–A7/TID0B/0C/UASID24 to the GM reference; identify actual absent/extra/unrecognized records without speculative labels. Any unsupported/inconclusive result remains explicitly classified; no blind repeat or fabricated completeness. State whether the actual installed feature is qualified, unsupported or still unresolved. Record response interpretation only at its demonstrated scope.

No new code, build/test suite, provider call, diagnostic transmission, vehicle operation, DTCclear/programming/actuation, parking-brake procedure or merge was performed during this review. No additional owner software download is needed. Physical completion remains pending the single original report.
