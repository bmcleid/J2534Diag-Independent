# R33 installed-driver and scalar qualification — November 30, 2026

Status: PENDING actual owner-PC/vehicle evidence. Owner explicitly authorized remaining-objective bullets2and3 and confirmed at the Windows laptop with RLink/SRX available. This is a new exact-build qualification, not a repeat required for prior offline acceptance. No physical result is claimed from this executor.

## Immutable target and ownership

Accepted R33 runtime666e60440f4b5e7954ff7f15d0dcb421f0485d5e; EXE SHA2563ddf628cd141b5a9dc08e014a791ca29cb3b73b56fcd38b4d2eeec2e68481dbb. R33 ZIP1937840bytes/bf35c8db12c83252ef8d584df1950e47595c2fab5cf7da6a7f64c15b35a1363a remains preserved on master. Source integration3173542 complete; no rebuild/new ZIP. R30 fallback retained. One scanner owns the adapter: close OneApp/other diagnostic applications; no simultaneous receiver or independent comparison tool connected to RLink.

## Ordered gate

1. Open existing R33, Vehicle tab, leave disconnected. Read the running process image path and on-disk executable SHA256 with Windows PowerShell: `Get-Process J2534Diag | ForEach-Object { Get-FileHash -LiteralPath $_.Path -Algorithm SHA256 | Format-List }`. This reads file/process metadata and sends no diagnostic request. A mismatch stops qualification; do not relabel a different release as R33.
2. Record selected installed provider name, actual registered FunctionLibrary path, bitness/file version/SHA256 and, where obtainable, the actual loaded module path. Provider display name (including ArtiDiag RLink) alone is insufficient. Registry04.04/05.00 and32/64views are metadata discovery only; do not load a native provider for preflight. No driver change/install requested. Static metadata is not functional compatibility acceptance.
3. Once identity is verified, use the existing Original J2534-Sharp receiver in explicit active diagnostics mode. Capture-only is the default and must be intentionally distinguished. Active Connect can issue existing Mode09/02 and22/F190 VIN-identification fallbacks; these read requests are within the owner-authorized compatibility gate. Check actual VIN against3GYFNEE31CS519173; wrong/missing VIN is evidence, not fabricated success. Do not enter Misfire Monitor/Mode06.
4. Select Fuel Trims for only the six existing enabled Mode01 PIDs:0C RPM,06/07bank1STFT/LTFT,08/09bank2STFT/LTFT,11throttle. Observe a bounded stationary sample under recorded actual operating conditions. No road test, throttle actuation, gear change, parking-brake procedure, reset/clear or sweep is part of this gate. Wait for a defined operating condition rather than inventing readings from plausibility.
5. Record selected response source/protocol, actual supported responses, displayed values, fresh/stale/unknown states and observed history; note channels with no reply without declaring unsupported from a single silence. Preserve one actual display observation corresponding to exported evidence. Do not compare asynchronous displays as though sampled simultaneously.
6. Select Vehicle tab first to stop the scalar reader/poller, then Disconnect. A failed stop/disconnect must retain evidence and state; do not force cleanup or kill a blocked app. Return to Fuel Trims while disconnected and Export session CSV so final outcome/events are included. This does not start polling with no channel. Retain any failure report and original target.
7. Review returned actual CSV:16columns; schema2; source/build/EXE/VIN/session identity; observations and summaries/counters; values/monotonic receipt/UTC semantics; missing/stale/zero distinction; stop/final disconnect sequence/outcome. File hash identifies received bytes; embedded identity is a claim to reconcile with the actual process/file check.

## Acceptance limits

Bullet2 requires actual exact-build/provider identity plus successful intended connection/stop/disconnect observations. Software/virtual-driver tests and old R21 success are reused but do not replace these facts. Current available tools control a Linux executor, not the owner's Windows laptop/physical RLink; operator actions and resulting evidence are necessary.

Bullet3 requires actual response attribution, displayed/exported value agreement, suitable observation duration and appropriate independent corroboration for an accuracy claim. Existing formulas/freshness/generation/disabled-prerequisite software acceptance is complete and reused. Standard formulas: RPM=((256A+B)/4); trims=(A-128)*100/128; throttle=A*100/255. Gauge/chart rounding and report precision differ as already documented.

The scalar CSV does not include raw CAN payload bytes. It can prove application-observation consistency, not a fresh raw-byte-to-sensor accuracy measurement by itself. If actual raw responses or suitable same-condition independent reference are absent, retain raw/vehicle-accuracy qualification as pending; do not invent proof or introduce a second scanner concurrently. Determine the smallest additional discriminator only from actual results. Mode06 interpretation is separate remaining-objective bullet4 and is not requested here.

No actual provider handle, connection, VIN or live scalar report has been obtained in this turn yet. Both requested bullets remain OPEN until evidence arrives. This record is preparation and coordination, not completed physical acceptance.


## Owner-PC identity evidence — November 30, 2026 Eastern

CONFIRMED from owner-supplied Windows PowerShell output (file/registration metadata only; no physical connection result yet):

- Running J2534Diag process image path: C:\Users\bmcle\OneDrive\Desktop\SRX RLink Project\J2534Diag-R33-Windows\J2534Diag.exe. On-disk EXE SHA256 `3ddf628cd141b5a9dc08e014a791ca29cb3b73b56fcd38b4d2eeec2e68481dbb` matches exact accepted R33.
- Registry entries `AA-RLink` / Name `Artidiag RLink` and `TOPDON - RLink` / Name `RLink` both report FunctionLibrary `C:\Program Files (x86)\TOPDON\ArtiDiagVci\PassThru464.dll`.
- DLL file metadata: CompanyName `TOPDON TECHNOLOGY Co.,Ltd`; ProductName `VCI J2534 Driver`; FileVersion `V1.17`.
- DLL SHA256 `0f72cc582305d358aa935ff5fca7264bfebbae7636891f24755bc0fcbdf12b95`.
- Owner read the PE-offset machine field: `0x8664` (AMD64). The Program Files (x86) directory name does not make this a 32-bit DLL.

These checks read file/registry/process-image metadata. They do not prove publisher signature, loaded-module identity, successful driver open/connect, actual VIN, scalar reception or disconnect behavior. No provider load occurred in the supplied commands. Both overall-objective bullets2/3 remain open at their physical/accuracy gates. Next authorized step: exact R33 original managed receiver, selected registered provider, active VIN connection while staying on Vehicle tab; other scanner applications closed. No Mode06/clear/programming/actuation or parking-brake action requested.
