# BCM-only qualification candidate — December 11, 2026

Owner Part5 / PR33 / feature/gm-readonly-module-expansion-20261203.
Accepted R35 and R36 EBCM READFIX artifact bytes remain unchanged. This is the
next bounded module candidate, not a replacement accepted release or a claim
of full-system coverage. No BCM vehicle read is authorized by software work.

## Evidence and exact scope

Reuse the already-reviewed original Car Scanner excerpt and Vgate route ledger,
as pinned in `docs/GM_MODULE_EXPANSION_2026-12-03.md`. The derived existing BCM
fixture retains source SHA256
0b12c6864ed7fe752bb1c949c362175c72ce52ab791a57474c6b9535c5fe2e86:
request `0000024103A9811200000000`, responder541, eight-byte direct A9 records,
`8147652919000000` historical C0765-29/raw19 example and exact
`81000000FF000000` terminal. This is a source-observed app label/route, not
authenticated installed-module identification. No new address or service is
guessed. Empty mask12 is not a fault-free verdict; raw status meanings remain
unverified. TPMS-related BCM DTC retrieval is not tire pressure/ID live data.

## Change

`GM_BCM_QUALIFICATION` selects only BCM in parent/child release policy and
standalone UI. Enabling both EBCM and BCM qualification symbols is a compile
error. Ordinary builds remain physically blocked; existing EBCM-only profile
retains its module/label/receipt behavior. BCM uses its own source-versioned
durable attempt receipt and release label R37-BCM-qualification. One attempt,
one exact request, no polling/retry or automatic reconnect.

Existing provider pin/reinspection, consumed four-condition consent, native
transport/read metadata/final transmit guard, process supervision, ownership,
evidence persistence, cleanup and dirty-marker behavior are reused. Native
transport, parser, request bytes and worker supervisor are unchanged. No new
clear/reset/security/programming/routine/actuation/manual-send function.

Packaging takes an explicit reviewed BCM argument, retains exact four runtime
files without rebuilding, and supplies BCM-specific collector/instructions.
It keeps the owner-present separate authorization requirement for a future
physical attempt. No parking-brake operation. Prior EBCM evidence/receipts are
never deleted or relabelled to make BCM available.

## Local new verification (complete)

Official .NET10.0.404 SDK archive SHA512 verified after workspace maintenance;
restored checkout is not an uninterrupted previous workspace. First/only new
changed-profile matrix: BCM15, EBCM13 and ordinary11 checks PASS. These39 checks
cover the changed qualification selector/denial/receipt/label boundary; they
are not a replay of the old native/parser/worker/UI suites. One intentional
combined-profile compile rejection is expected and its log retained; no
unexpected app/harness failure occurred in these local checks.

Full current product-source/net481 crosscompile PASS, 0 errors, two existing
unused designer-field warnings. This excludes resource embedding and is not
Windows execution. Updated actual UI harness crosscompile PASS, 0 warnings or
errors. Synthetic packaging identity/manifest/ZIP CRC/BCM instructions/request/
responder/collector and workflow YAML/Python syntax checks PASS. Local logs in
`docs/evidence/bcm-qualification-20261211`. Accepted suites and vehicle reads
were not repeated.

## First Windows artifact gate

This is a new runtime artifact, using its first focused Windows gate budget.
Actual product/resources/harness build, then BCM-only controls → existing
product worker → exact previously compiled fake (same SHA256, no C rebuild)
→ partial-timeout two twelve-byte native records → raw report/export → cleanup,
and actual standalone BCM startup/normal Close. Exact request/one native write
is asserted. Existing negative-harness guard result is reused, not rerun.
Packaging must preserve those exact Windows outputs and validate PowerShell
syntax/runtime equality. Previous EBCM/native/Mode06/scalar/accepted checks are
not rerun. At this source checkpoint Windows result/package is PENDING.

## Cross-track correction and remaining work

Reviewed current GDT historical EBCM GUI result and its admission of our recovered
file; no GDT code/physical authorization is transferred. Vgate retains ownership
of definitions. Its December11 source review corrected the 4C9 reserved field:
16 bits from byte2 end at byte3; no defined field requires byte4. The previous
length-conformance blocker in this branch's December10 intake is superseded.
Temperature remains a standards-backed provisional research interpretation,
not independently verified SRX physical temperature. No broadcast decoder is
added here. Source: logger6a242b6/docs/VGATE_4C9_FOUR_BYTE_DECISION_2026-12-11.md.

BCM physical qualification remains OPEN, requiring later separately scoped
owner readiness/authorization after a concrete candidate is independently
verified. Do not repeat R35/EBCM acceptance. AFL physical qualification, AWD
addressing/definitions, module identity and interpreted live data remain open.
No merge, sibling runtime edit or new vehicle operation occurs in this work.
