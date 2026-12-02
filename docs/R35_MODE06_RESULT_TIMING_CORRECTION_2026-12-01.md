# R35 Mode06 result-response timing correction — December1,2026 Eastern

Owner explicitly requested completing bullet4 after the retained-cylinder6 repair plan. Part4 Analyze J2534Diag owns this independent utility only. Starting feature/scalar-raw-evidence24196b53c1c01af78c51f55ba7b0403646184878, DraftPR32unmerged; accepted R34 remains fallback. No vehicle scan or provider access is required.

## Original evidence and correction

Original private report libfile_9e5008e04b88819197210d41b1939a6d/ca695ecd0d8c9488e1813b53d3d4d1fb80385543f3d669104d4475359b68ea7d establishes six advertised MIDs and complete source7E8 result payloads. R34 accepted10records/A2–A6; A7 was retired before its complete0B=0/0C=1 reply arrived. The untouched original remains evidence; no ignored row is rewritten as accepted.

Production change is deliberately narrow: availability stays300ms, result replies get a separate500ms budget before request retirement. Source/MID/advertisement/session/cancellation guards,50msgap,128request/30second scheduling bounds, no-retry behavior, decoder/report format and all other subsystems are unchanged. These are application budgets, not newly asserted OEM timing specifications. Source does not infer why the actual reply reached the app late. Scalar R34 raw-evidence correction and accepted bullets2/3 are unchanged.

## Replay provenance and limits

Tests/mode6-timing/OwnerPayloads.json extracts six original availability payloads and six original complete result payloads, with no VIN/session metadata; original source SHA retained. Exact payload equality checked. The logical A7 schedule uses106ms send/host cost and416ms completion to reconstruct the recordedUTC order (NoResponse around406ms, late reply around416ms). This is a deterministic reproduction of that boundary, **not** an actual monotonic/bus trace or a new physical timing measurement. It must never be described as a new R35 vehicle test.

Local exact-preserved-R34 EXEbd05d07bd7fa261e0808157ec8114504c4eb9c4a9a0bae01322a070388bb14d7 reproduced the original10accepted/twoignored A7 record outcome:9new focused witness checks PASS. This original binary was extracted, not rebuilt. Original package SHA verified. The production model/report/decoder/build-identity source then compiled with warnings-as-errors and passed49new focused correction checks: normal retained-reply acceptance, exact new boundary, expired reply still retained/rejected, wrong source/prior monitor refusal, cancellation/stopped-session rejection, export/readback. All five previously accepted cylinder pairs remain byte-identical. UI harness also compiled locally against retained R34 dependencies; Windows actual UI execution pending.

Initial local portable Mono run lacked a Newtonsoft numeric/runtime dependency and stopped with TypeLoadException before replay; restored missing portable Mono assemblies, then exact original witness ran PASS. This was executor dependency setup, not product or replay failure. No identical hosted rerun or old suite was used.

## New artifact gate and preservation

One focused Windows event will compile full product and only newTimingUi harness, with registry preflight and before/after zero handles. It replays through actual production poller/session, UI marshaling, all12gauge values and export/parser, plus only the49new timing checks. Prior R27regressions, R28dialogs, R29review, R30/R31/R32Mode06suites and R33/R34scalar evidence are reused, not rerun. Baseline workflow explicitly skips mode6-timing marker to prevent duplicate build.

After passing, package exact tested R35, hash/CRC/manifest verify, run unmodified preserve_build.py with exact acceptedhash/keep6/push on the same feature branch. Preserve R34/R33/R30fallbacks; source/build/preserve commit identities must be recorded from actual results. The preserve commit must reach master before feature deletion; no merge or deletion is authorized. Windows result/package/preservation remain PENDING until actual logs and bytes are checked.

## Completion contract

Close bullet4's software acceptance gap only when original six-cylinder support/definition evidence plus exact corrected-build replay proves twelve accepted matching gauge/report values and all new guard cases pass; record no new physical R35 test and no guaranteed future bus/driver timing claim. Mode06Schema1 does not include disconnect events; previous scalar lifecycle evidence remains at its tested scope. Mechanical diagnosis and unsupported proprietary/Mode06 mappings remain unverified. No new owner command/scan/screenshot/download is required for offline correction acceptance.
