# Focused R35 owner-PC/RLink/SRX acceptance — December 2, 2026 Eastern

**Status: focused actual R35 gate PASS, recorded December 2 and reviewed/owner-confirmed December 3, 2026 Eastern.** The owner requested completion and answered “Yes, ready now.” This is Part 4 Analyze J2534Diag only. No new product build, broad suite, driver identity exercise or repeat six-channel qualification.

## Current physical acceptance — reviewed December 3, 2026 Eastern

**CONFIRMED PASS:** actual December 2 R35 owner reports match the accepted running EXE and project VIN; all12Mode06 result records match original payloads for advertisedA2–A7, including cylinder6history0/current0. Owner confirms **both cylinder6gauges showed values; no disconnect error**. Mode06Stopped14:48:11.6767695Eastern precedes finalDisconnectPending14:48:13.0751841/Succeeded14:48:13.4413141 and both exports. Earlierpre-session disconnectpair retained separately; the lifecycleCSV is deliberately event-only, not a new scalar session.

[Actual R35 acceptance and exact original-file identities](R35_OWNER_PHYSICAL_ACCEPTANCE_2026-12-03.md); [independent audit](evidence/R35_OWNER_PHYSICAL_AUDIT_2026-12-03.json). Originalsix-item practical acceptance now closes at the documented capabilities and limits using actualR35evidence, not documentation alone. Previous no-physical-R35/pending statements describe dated earlier checkpoints. R35 is accepted at this managedMode06/report/stop/disconnect scope plus prior software acceptance; R34/R33/R30 remain fallbacks. No further scan/build/owner command is needed. Timing guarantees, native/universal compatibility, lossless capture and mechanical diagnosis remain unverified.

## Exact artifact

Use the exact accepted, git-preserved J2534Diag-R35-Windows.zip:1,936,966bytes, SHA256 `1cc15d677bb6bb1226bb76fae256def6b63490f536ee5773cc4cb9798eecb38d`. EXE SHA256 `0eb743fb209b56a022b5fdc2c470cc961d258c3204ae7c3964579000be20f760`; runtime source51099eedba853f7680d4e2274322347872fbe0d2. Extracted from current master and independently ZIP/EXE-hash/CRC verified, not rebuilt. Delivery Librarylibfile_9c6fb5b61b0c8191b6f7fed68b47c3ec.

## Sole session and initial identity

Close other diagnostic applications, including OneApp, vendor scanners and any older J2534Diag. Preserve previous report evidence rather than killing a connected process. Extract into a separate R35 directory with its nine supporting/package files. Launch disconnected with SRX off; expected title R35/51099eedba85. Confirm one running J2534Diag process and exact EXE identity once; do not repeat registry/DLL discovery. Do not proceed on mismatch.

## Owner running-image identity — December 2, 2026 Eastern

**CONFIRMED:** owner PowerShell enumerated exactly one running J2534Diag process and hashed its actual executable path `C:\Users\bmcle\OneDrive\Desktop\SRX RLink Project\J2534Diag-R35-Windows\J2534Diag.exe`. SHA256 `0EB743FB209B56A022B5FDC2C470CC961D258C3204AE7C3964579000BE20F760` exactly matches accepted/preserved R35. Identity gate PASS; no repeat driver/DLL check required. This confirms the running image only; actual connection/Mode06/stop/disconnect/export results are still pending. Continue the already authorized single focused operation below.

## Single focused operation

1. While disconnected, disable both reference gauges for cylinders7/8. Return to Vehicle. Keep cylinders1–6 enabled.
2. With the SRX stationary in Park outdoors and engine idling, connect using the already established Artidiag RLink provider, Original J2534-Sharp receiver,11-bitCAN500kbps, capture-only unchecked. Only J2534Diag may own the adapter. Connect once; retain observed connected/VIN status. No throttle test, drive cycle, DTCclear/programming/actuation or parking-brake procedure.
3. Select Misfire Monitor once. Let one bounded snapshot finish; do not leave/re-enter to retrigger. Record the actual status/source and whether cylinder6's two gauges display returned values. Counts need not equal the old R34 payload. Negative/no-response/unavailable evidence is a valid retained outcome, not an instruction to retry.
4. Select Vehicle to stop Mode06 readers, then Disconnect once. Record whether disconnected status appears or an error is shown. On failure stop the procedure and retain application/report/error; do not force-kill or repeatedly reconnect.
5. After successful disconnect, engine off. Return to Misfire Monitor while disconnected and export `R35-SRX-Mode06-20261202.mode6.json`.
6. Still disconnected, select Fuel Trims and Export session to `R35-SRX-Lifecycle-20261202.csv`. This is an **event-only lifecycle export**, not a new scalar recording. The persistent report is subscribed to manager DisconnectOutcomeChanged even if scalar polling never started; Event adds Pending/Succeeded/Failed rows independently of Begin. StartApiAndThreads returns immediately when Channel is absent. Expect no scalar SessionStart/observations; metadata SessionState may be Idle, ConnectionMode Not started and VIN/session blank. Do not mislabel that as failed polling or invent a new session.
7. Preserve both original exports and actual visible/disconnect observations. No new screenshot is mandatory; direct owner observation can corroborate displayed behavior. Do not close/discard unsaved evidence after an error.

Mode06 Schema1 lacks final disconnect outcome; event-only scalar CSV supplies the separate manager lifecycle evidence. The same exact running EXE/process check plus recorded source/hash/time/context links their provenance; do not invent a shared cross-report session identifier.

## Acceptance review after owner results

Read original bytes, sizes and SHA256, exact schema/build/EXE/VIN/source, advertisement/justified requests, original record fields and display outcome; distinguish missing/rejected/negative/zero; verify actual R35 cylinder6 handling. Compare counts only with that session, not old operating-period values. Check recorded Mode06 stop and event-only CSV Pending/Succeeded/Failed/metadata chronology, no redundant disconnect, no hidden errors. No repeat of the7,200synthetic/681actual scalar checks or old dialog/historical suites.

A returned file or successful offline replay alone is not physical acceptance. If a demonstrated defect remains, retain it and run the smallest offline investigation before any corrected build. Do not advance the final six-item status without actual owner results. Current R35 software acceptance and R34physicalfallback remain unchanged.

## Administrative work completed alongside preparation

PRs1–29 closed as superseded/incorporated, with PR31/PR32 integration links and original descriptions preserved. Fresh API0openPRs; all29original head/branch identities still present,38branches total. No separate merges/deletions. See [closure evidence](evidence/J2534DIAG_ARCHIVAL_PR_CLOSURE_2026-12-02.json).
