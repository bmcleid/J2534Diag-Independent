# Sustained Fuel Trims review — R33 candidate

## Scope/status

Part4 Analyze J2534Diag, owner feature/native-gui-capture-preview from94f2d6f6da058e937ea5dc1e53c47d7eacf3678e; PR29 open/Draft/unmerged. Authorized20-step offline sustained scalar trust review, claimed in canonical registry90b543540549ae90a4e1dcff1c91d315c93fade3. Fresh index293/registry/coordination/CI/GM SI index,36branches and29open Draft PRs inspected. No competing scalar review implementation found. Checkout restored directly from owner repository after scratch pruning; no owner files requested.

**CONFIRMED scoped offline software acceptance:** product666e60440f4b5e7954ff7f15d0dcb421f0485d5e; Windows46336497073/job141577932574 SUCCESS first focused run, no retry. Actual logs inspected. Before candidate compilation, exact unchanged R32 witness reproduced8 inappropriate new chart points across six disabled prerequisite cases. R33 passed66 focused checks (30model+36production UI/evidence checkpoints),7200accepted observations/7230eligible frames/30coalesced,600half-second logical cycles. No full/history/native/virtual/R28/R29/R31/R32 suite repeated. Product0errors/2pre-existing unused-field warnings; harness/witness0errors/warnings. Exact accepted package preservation/synchronization receipts recorded below at closure. Local30 new model assertions pass; changed form/helper/harness seam compile against retained exact R32 dependencies succeeds (seven expected duplicate-source/type warnings plus two existing unused-variable warnings); baseline witness compiles. No local GUI execution claimed. Private Mono toolchain restored from matched Debian snapshot packages. Exact R32 ZIP1937172bytes SHA2561315afd6a9535c1d8c5a183ad71ce65b2eb0f91f400e31e039fb14b230323672 and EXEc2d4f7568dc1a34eef03700b90d696fb0be87d38345bc1c11ed88895c058e860 restored from master5114717; CRC/hash independently pass. R32 remains accepted unchanged until candidate passes.

## Coverage reused, not rerun

- Existing FuelTrimSampleStateTests: valid/invalid11/29-bit scalar framing, protocol/source isolation, genuine zero versus absent, exact freshness boundary, out-of-order/future/nonfinite/range rejection, session clear.
- Existing FuelTrimSessionReportTests.ExtendedContinuity:60000 observations,20000-row eviction, exact lifetime summaries, concurrent exports, source/VIN/mode session identities, post-snapshot dirty acknowledgement and enabled PID set changes. Wall-clock jumps already tested against monotonic freshness.
- Existing FuelTrimFormIntegrationTests: actual source/zero/formula/timer/partial-loss/quiet-stop/restart, coalescing,96queue capacity/extra discards,16source cap/17th rejection, queue retirement race, idle exports and report/save/close behavior. R24 source91305fe/run45636468682 covers queue/source/race boundaries; R27 source6d8b754/run45732398202/job139617345802 has6774regression assertions including92report/86form. R28close dialogs and R29/R31/R32 new feature acceptance also retained. Do not buy those checks again.
- New gap is combined production sustained queue→decode→UI/chart→CSV behavior under deterministic delayed/backlogged input, and disabled-prerequisite chart gating. This is not another report-only60000-row test or general historical suite.

## Primary formula verification

Original ISO15031-5:2006 AnnexB Tables B.7–B.10, B.13 and B.18 reviewed: PID06/07/08/09=(A−128)*100/128%, PID0C=(256*A+B)/4rpm; PID11=A*100/255%. Independent endpoint/midpoint vectors added for six channels. Standard information is generic PID semantics, not proof of installed-SRX PID support or sensor accuracy. The narrow existing six-channel framing intentionally does not claim optional bank3/4 support. Original standard used for technical verification only; no licensed PDF redistributed.

Primary source: https://share.qclt.com/%E6%B1%BD%E8%BD%A6%E8%AF%8A%E6%96%AD%E5%8D%8F%E8%AE%AE2/ISO-15031-5%5B1%5D.pdf (Tables B.7–10 pp120–121, B.13 p123, B.18 p124, printed pagination). The redirected Autonerdz1979v3 PDF was inaccessible; it is not treated as verified evidence.

## Confirmed defect and correction

Source inspection: FuelTrimForm.RefreshFuelDisplay(recordHistory:true) hides a disabled gauge, but its old TryBank call has no enabled prerequisite check. A fresh cached disabled trim/RPM/throttle can therefore contribute a NEW chart point when another scalar update arrives. The verified scoped correction uses an enabled-PID-aware TryBank overload, requiring both trim PIDs, RPM and throttle for the selected bank. Existing historical cells and saved observations are retained. Unaffected enabled bank continues; no disabled value becomes a fabricated zero.

The Windows witness reproduced eight inappropriate points across six disabled-prerequisite cases on the unchanged exact R32 executable, with zero providers/handles, BEFORE candidate compilation proceeded. Candidate has a private monotonic timestamp delegate defaulting to Stopwatch.GetTimestamp, used consistently at receive/accept/display/export/stop, allowing deterministic logical-time testing without waiting five actual minutes. Production clock/freshness policy remains the same two seconds. No support discovery or physical diagnostic request is added.

## New focused gate design

Local30 new assertions: six verified formula vectors/endpoints and enabled-dependent bank exclusion/resume/source/freshness checks. One focused hosted gate runs exact R32 witness, then builds only the corrected product and narrow harness. Production queue/decoder/Flush/display/report/export are exercised with600half-second logical cycles, two responders/six PIDs=7200 accepted observations,30 deliberately coalesced frames and7230eligible frames. Independent fixture values/source/PID/arrival keys are compared to every exported observation and six1200-count summaries. Other cases cover delayed acceptance/stale report and blank new history, exact2s zero boundary, continuing RPM with stale trim, retired backlog/new generation and expired source switch. Disabled checkbox gating is exercised for all six prerequisites. Prior timer/reconnect/capacity/row-eviction/native/provider controls reused.

Five logical minutes and bounded-input tests are NOT real-time throughput measurements or physical provider/vehicle qualification. Charts store exact backing doubles but existing display cells show whole percentages by integer truncation; scalar gauges show up to3decimals, CSV retains round-trip precision. No OEM diagnostic threshold or fuel-trim diagnosis is inferred from those visualizations. This review does not silently change chart precision/colors.

## Remaining objective boundaries

No physical RLink/provider/vehicle connection, diagnostic transmission, DTC clear, programming, actuation, sibling runtime work or merge. R32 owner-PC synthetic report opening and accepted R30 fallback remain intact. Installed-SRX Mode06 support/TID/scaling/calibration and actual sustained scalar accuracy remain unverified. New package only justified if baseline defect reproduces and focused correction passes; exact accepted CI ZIP must then be Git-preserved before closure. No owner repeat scan/launch/screenshot required.

## Independent artifact review

Exact package1937840bytes SHA256bf35c8db12c83252ef8d584df1950e47595c2fab5cf7da6a7f64c15b35a1363a; EXE3ddf628cd141b5a9dc08e014a791ca29cb3b73b56fcd38b4d2eeec2e68481dbb. GitHub package wrapper15339789421 is1936608bytes SHA256d5eea94dddf88b2c09150dcf8f0488c7663b494ed854e6f6ab5fe5647ce38df9. Exact CI evidence15339684804 is2074836bytes SHA25603601813d91a8befaa3cbae739cbdd2c7cdf0b8a8fbba7440775d529176765d1. Download/CRC/all9payloadhashes/source/run/executable log identity verified; wrapper and inner delivery ZIP are distinct bytes.

Independent Python CSV inspection:7200observation rows and7200unique arrival/source/PID keys; all Fresh/age0 in sustained snapshot; six PID summaries1200each;7230eligible/30coalesced metadata; exactR33source/build/EXE provenance. sustained.csv2990402bytes SHA2564c9171b78ad8da60ae563b709cc158cff81875aee0c5f3d642b9c86337e9f3ea. GUI harness additionally matched every decoded value/source/arrival key against independent synthetic fixture values and tested delayed/partial-loss CSV states.

Actual final UI image inspected: R33/666e60440f4b, source0x7E8/Mode01, fresh syntheticRPM1500/STFT12.5 while other gauges Unknown/stale, blank new history, Disconnected/blankVIN. This is hosted logical-time fixture evidence, not Cadillac data or an owner-PC acceptance. The native freshness timer is deliberately stopped for deterministic time; health label in the saved image reflects its last explicit refresh (7208accepted) rather than claiming instantaneous post-restart counter refresh. Real timer expiry/cadence was already accepted in prior tests and is reused, not newly measured here.

The runtime correction is warranted by the exact baseline witness. New package does not include synthetic sustained CSV as vehicle data; it retains the unchanged R32 synthetic Mode06 example with correct recorded exporter identity. R30 owner-PC fallback and R31/R32 packages remain preserved. No owner install/launch/scan required for this offline milestone.

## Accepted artifact preservation

- [J2534Diag-R33-Windows.zip](https://chatgpt.com/library?file_id=libfile_709d631b83748191a9cb35069bc57a14&account_id=personal),1937840bytes SHA256bf35c8db12c83252ef8d584df1950e47595c2fab5cf7da6a7f64c15b35a1363a; EXE3ddf628cd141b5a9dc08e014a791ca29cb3b73b56fcd38b4d2eeec2e68481dbb. Libraryversion0/backing file_00000000a28c81f69e16b887dd73c291, save/local identity confirmed.
- [Combined sustained evidence](https://chatgpt.com/library?file_id=libfile_0b879ef168a48191b17c18743e26f7db&account_id=personal),1996264bytes SHA256d9a50b2f658f40d819b3bcc74941dcd19622767f0af6047c82a089c9c95dbc00. Libraryversion0/backing file_000000000bd081f693f17ae44a079e92, save/local identity confirmed. Contains exact CI evidence (including accepted R32 baseline ZIP/witness/logs/CSVs/UI image), local model/compile logs and independent CSV verification/hash ledger. Source/harness changes retained in Git, no licensed PDF copied.
- **Exact accepted ZIP on master** [0c445ed3cb8ed2909fb316277ac39adf7427a2aa](https://github.com/bmcleid/J2534Diag-Independent/commit/0c445ed3cb8ed2909fb316277ac39adf7427a2aa), preserved-builds/j2534diag/vR33/J2534Diag-R33-Windows.zip plus SHA256SUMS.txt. Unmodified preserve_build.py --product j2534diag --version R33 --keep4 --expected-sha256 bf35c8db12c83252ef8d584df1950e47595c2fab5cf7da6a7f64c15b35a1363a --push passed identity/copy/checksum/local commit6280c04. CLI push failed absent credentials. Authenticated guarded non-force Git Data API published identical blob0a94c91486ff58c45cb861bfd51d206b6ead8fc0 and whole script tree60646949e9ae7024faf048b28c3467446124b71c with identical preserve message. Remote metadata differs; no hash workaround or replacement rebuild. --keep4 intentionally retains R30/R31/R32/R33 so the owner-PC fallback and prior accepted stages stay directly available. Fresh remote Git readback verified exact new ZIP/EXE SHA/CRC/checksum/tree. No external mirror refresh claimed. Runtime PR29 remains Draft/unmerged.

## Twenty-step closure

| Step | Confirmed result |
|---|---|
| 1 | Scoped ownership claim90b5435; current shared records/owner/branch/PR evidence read. |
| 2 | Prior scalar/form/report/long-run coverage inventoried and reused. |
| 3 | Production frame→queue→decode→source state→display/chart→CSV path traced. |
| 4 | Six standard PID formulas verified against primary ISO tables;30new model checks pass. |
| 5 | Only combined production sustained/delayed/disabled dependency gaps selected. |
| 6 | Deterministic monotonic test seam;600half-second/two-responder fixture prepared. |
| 7 | Actual form processing exercised with zero providers/handles and logical ownership only. |
| 8 | Both responders kept separate; selected display/other-source bank totals checked across cycles. |
| 9 | Delayed UI acceptance and continuing RPM with absent trim exercised. |
| 10 | Exact2s true-zero boundary versus2s+1tick staleness verified. |
| 11 | Existing out-of-order/future timestamp checks reused; new retired sustained backlog check passes. |
| 12 | New generation resumes after backlog retirement; prior stop/reconnect suites reused. |
| 13 |30coalesced callbacks reconciled with7230eligible/7200accepted; prior96-capacity/source/drop checks reused. |
| 14 | Disabled gauge remains Disabled; dependent NEW chart points excluded, unaffected bank preserved. |
| 15 | Exact backing sums/source/freshness checked; existing whole-percent chart display precision documented. |
| 16 | Every7200CSV value/source/arrival/freshness matched fixture; independent unique-key/count/summary/counter/provenance checks pass. |
| 17 | Exact R32 baseline reproduced8disabled-prerequisite points; narrowly corrected enabled bank dependency gate. |
| 18 | Local30model/changed-form+witness compile pass; one focused Windows46336497073 passes66checks and exact baseline witness; no full rerun. |
| 19 | Exact tested R33 warranted, saved/delivered and Git-preserved on master, older fallback builds retained. |
| 20 | Owner/current handoff/shared registry/coordination/index updated and read back; final receipt below. |

All20 authorized offline review/fix/verification actions are complete at this scope. Physical installed-SRX compatibility/accuracy remains a separate UNVERIFIED boundary, not a failed offline gate or a request to repeat accepted tests. No additional owner action is required.

## Final synchronization receipts

Owner record/current handoff closure2675fab4f100375d3b80ad17e70eed5682b95d96 read back. Canonical registry4a95c810331b748b4b71fdd100b0fd8a71765964 and cross-track2f557a70e6142dce90f332665c684f344610abff read back with the exact R33 entry. Shared Index same identitylibfile_e6eb5452640c8191baf62dbcbb1cc5ed guarded294→295 update succeeded, local identity applied, new acceptance/master-preservation entry read back; current unrelated track entries retained. PR29 rechecked open/Draft/unmerged. No automatic transcript synchronization/mirror refresh claimed.
