# R34 scalar response evidence correction

Owner: Part 4 - Analyze J2534Diag. Branch `feature/scalar-raw-evidence`, based on maintained master `47c93b2e5584bbc2c81664c25e75fe341b3b317e`.

## Problem and behavior

The accepted R33 scalar export retained decoded observations but omitted their original response bytes. This prevented an independent raw-response-to-value calculation from that file. The existing live R33 session, exact original CSV hash, display consistency, stop and disconnect acceptance remain valid; missing bytes cannot be recovered by reversing its values.

R34 snapshots the complete accepted application-received CAN frame as immutable hexadecimal text at framing, including the four-byte big-endian identifier, single-frame PCI and trailing padding, with original RxStatus. The same input object supplies the decoder and travels through the bounded/coalescing UI queue into its observation. The existing 16-column Schema2 is retained: observation Details adds RawEvidence, RawFrameHex, RxStatus, RawFormat and Protocol. Existing Saved session review exposes Details unchanged. No extra row, sidecar, request, polling change, listener or provider handle is introduced. Missing evidence is explicitly Unavailable; state transitions do not invent bytes. Source/PID disagreement is refused.

`python tools/verify_scalar_report.py report.csv` independently recalculates all six standard Mode01 values from retained bytes and compares them with exported Value, identifier, PID, protocol, status and single-frame length. PASS/exit0 means all observation rows checked; FAIL/exit1 reports corrupt/mismatched evidence; INCOMPLETE/exit2 means absent raw evidence or unverified UDS-F4 mapping. It never reconstructs frames from values and does not promote UDS mappings. This verifier checks the paired observation evidence, not all export lifecycle semantics or physical sensor calibration.

## Validation selection

Local actual production framing/report/formula source compiled with Mono C# warnings-as-errors; 273 focused checks passed, producing 54 observations across two11-bit responders and one29-bit responder, all six PIDs, zero/intermediate/max encodings. Source/PID mismatch refusal and receiver-buffer reuse are covered. Independent Python verification of that actual export:54verified/0unverified/0errors/PASS. Legacy fixture explicitly INCOMPLETE. Focused verifier corruption cases cover value/bytes/source/PID/status/truncation/duplicatefields/nonfinitevalues/missingevidence and labelled UDS. YAML, project XML, actual queue-call wiring and git whitespace checks pass.

One new scoped Windows gate is planned for this changed artifact: compile full actual product and narrow harness, exercise actual UI queue/decoder/export/SavedSessionReport with reused buffers, coalescing, retired generation and delayed stale observation, then independent Python export checks. No R27 full regression, historical controls, prior dialog suite, R33 sustained suite, owner launch check or vehicle session will be repeated. Windows acceptance and package preservation are pending until actual logs are inspected. Existing R33 remains accepted fallback; no overwrite or master merge authorized by this correction.

## Limits

This corrects future report evidence retention. It does not retroactively add bytes to R33-SRX-Live-20261201.csv (SHA2564435b44b51618099768cf4eaba736980e360359e85a612f30029237bd770798c), prove physical sensor calibration, identify an ECU solely from its CAN ID, or establish lossless capture. Reports still record bounded UI-accepted observations; coalesced/dropped/evicted frames retain aggregate accounting, not per-frame raw records. No new physical qualification is claimed or requested. Mode06/TCM/TFP, sibling applications and accepted build identities are unchanged.

## First Windows outcome and narrowly scoped recovery

Run46697446855/job142821273264 on sourcee5128bbc2d98e7c839498c2c9da8552b58bb6c84 is **FAILURE — HARNESS**. Full actual product and harness compilation passed (two existing unused-field warnings);273model checks and14actual UI queue/export/parser checks PASS, zero registered providers/handles.13independent verifier acceptance/corruption cases PASS. Actual model.csv54/54 and UI.csv8/8 observations independently recalculated PASS; legacy.csv correctly INCOMPLETE/exit2. The workflow then propagated this expected last native exit2 as a failed PowerShell step. No product failure established. Packaging was skipped, and the first workflow retained diagnostic outputs but omitted its compiled runtime.

Recovery fixes the terminal exit handling and retains failed runtimes in future. Because the prior executable was not retained, a product rebuild is necessary; it will receive a new exact source stamp and hash. Before reusing passed checks, recovery proves all production/tool inputs identical to e5128bb. It skips the already-passed273model/13verifier cases and runs only14actual queue/export checks plus eight independent recalculations on the new executable before packaging. No old full suite, physical session or unchanged-SHA job retry. Acceptance/package/preservation still pending recovery logs.
