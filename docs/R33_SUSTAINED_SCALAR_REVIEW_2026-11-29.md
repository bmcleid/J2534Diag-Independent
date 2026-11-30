# Sustained Fuel Trims review — R33 candidate

## Scope/status

Part4 Analyze J2534Diag, owner feature/native-gui-capture-preview from94f2d6f6da058e937ea5dc1e53c47d7eacf3678e; PR29 open/Draft/unmerged. Authorized20-step offline sustained scalar trust review, claimed in canonical registry90b543540549ae90a4e1dcff1c91d315c93fade3. Fresh index293/registry/coordination/CI/GM SI index,36branches and29open Draft PRs inspected. No competing scalar review implementation found. Checkout restored directly from owner repository after scratch pruning; no owner files requested.

PENDING focused Windows baseline witness, candidate build and acceptance/preservation. Local30 new model assertions pass; changed form/helper/harness seam compile against retained exact R32 dependencies succeeds (seven expected duplicate-source/type warnings plus two existing unused-variable warnings); baseline witness compiles. No local GUI execution claimed. Private Mono toolchain restored from matched Debian snapshot packages. Exact R32 ZIP1937172bytes SHA2561315afd6a9535c1d8c5a183ad71ce65b2eb0f91f400e31e039fb14b230323672 and EXEc2d4f7568dc1a34eef03700b90d696fb0be87d38345bc1c11ed88895c058e860 restored from master5114717; CRC/hash independently pass. R32 remains accepted unchanged until candidate passes.

## Coverage reused, not rerun

- Existing FuelTrimSampleStateTests: valid/invalid11/29-bit scalar framing, protocol/source isolation, genuine zero versus absent, exact freshness boundary, out-of-order/future/nonfinite/range rejection, session clear.
- Existing FuelTrimSessionReportTests.ExtendedContinuity:60000 observations,20000-row eviction, exact lifetime summaries, concurrent exports, source/VIN/mode session identities, post-snapshot dirty acknowledgement and enabled PID set changes. Wall-clock jumps already tested against monotonic freshness.
- Existing FuelTrimFormIntegrationTests: actual source/zero/formula/timer/partial-loss/quiet-stop/restart, coalescing,96queue capacity/extra discards,16source cap/17th rejection, queue retirement race, idle exports and report/save/close behavior. R24 source91305fe/run45636468682 covers queue/source/race boundaries; R27 source6d8b754/run45732398202/job139617345802 has6774regression assertions including92report/86form. R28close dialogs and R29/R31/R32 new feature acceptance also retained. Do not buy those checks again.
- New gap is combined production sustained queue→decode→UI/chart→CSV behavior under deterministic delayed/backlogged input, and disabled-prerequisite chart gating. This is not another report-only60000-row test or general historical suite.

## Primary formula verification

Original ISO15031-5:2006 AnnexB Tables B.7–B.10, B.13 and B.18 reviewed: PID06/07/08/09=(A−128)*100/128%, PID0C=(256*A+B)/4rpm; PID11=A*100/255%. Independent endpoint/midpoint vectors added for six channels. Standard information is generic PID semantics, not proof of installed-SRX PID support or sensor accuracy. The narrow existing six-channel framing intentionally does not claim optional bank3/4 support. Original standard used for technical verification only; no licensed PDF redistributed.

Primary source: https://share.qclt.com/%E6%B1%BD%E8%BD%A6%E8%AF%8A%E6%96%AD%E5%8D%8F%E8%AE%AE2/ISO-15031-5%5B1%5D.pdf (Tables B.7–10 pp120–121, B.13 p123, B.18 p124, printed pagination). The redirected Autonerdz1979v3 PDF was inaccessible; it is not treated as verified evidence.

## Candidate defect and correction

Source inspection: FuelTrimForm.RefreshFuelDisplay(recordHistory:true) hides a disabled gauge, but its old TryBank call has no enabled prerequisite check. A fresh cached disabled trim/RPM/throttle can therefore contribute a NEW chart point when another scalar update arrives. Proposed scoped correction uses an enabled-PID-aware TryBank overload, requiring both trim PIDs, RPM and throttle for the selected bank. Existing historical cells and saved observations are retained. Unaffected enabled bank continues; no disabled value becomes a fabricated zero.

A Windows witness must reproduce eight inappropriate points across six disabled-prerequisite cases on the unchanged exact R32 executable, with zero providers/handles, BEFORE candidate compilation proceeds. Candidate has a private monotonic timestamp delegate defaulting to Stopwatch.GetTimestamp, used consistently at receive/accept/display/export/stop, allowing deterministic logical-time testing without waiting five actual minutes. Production clock/freshness policy remains the same two seconds. No support discovery or physical diagnostic request is added.

## New focused gate design

Local30 new assertions: six verified formula vectors/endpoints and enabled-dependent bank exclusion/resume/source/freshness checks. One focused hosted gate runs exact R32 witness, then builds only the corrected product and narrow harness. Production queue/decoder/Flush/display/report/export are exercised with600half-second logical cycles, two responders/six PIDs=7200 accepted observations,30 deliberately coalesced frames and7230eligible frames. Independent fixture values/source/PID/arrival keys are compared to every exported observation and six1200-count summaries. Other cases cover delayed acceptance/stale report and blank new history, exact2s zero boundary, continuing RPM with stale trim, retired backlog/new generation and expired source switch. Disabled checkbox gating is exercised for all six prerequisites. Prior timer/reconnect/capacity/row-eviction/native/provider controls reused.

Five logical minutes and bounded-input tests are NOT real-time throughput measurements or physical provider/vehicle qualification. Charts store exact backing doubles but existing display cells show whole percentages by integer truncation; scalar gauges show up to3decimals, CSV retains round-trip precision. No OEM diagnostic threshold or fuel-trim diagnosis is inferred from those visualizations. This review does not silently change chart precision/colors.

## Remaining objective boundaries

No physical RLink/provider/vehicle connection, diagnostic transmission, DTC clear, programming, actuation, sibling runtime work or merge. R32 owner-PC synthetic report opening and accepted R30 fallback remain intact. Installed-SRX Mode06 support/TID/scaling/calibration and actual sustained scalar accuracy remain unverified. New package only justified if baseline defect reproduces and focused correction passes; exact accepted CI ZIP must then be Git-preserved before closure. No owner repeat scan/launch/screenshot required.
