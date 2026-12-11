## December 11 correction — 4C9 field length

The earlier length-conformance concern below is superseded: Vgate source review 6a242b6, docs/VGATE_4C9_FOUR_BYTE_DECISION_2026-12-11.md, confirms the reserved16-bit field starts at byte2 and ends at byte3. All defined fields fit four bytes. No missing-byte4/revision blocker remains. Temperature stays provisional because independent SRX physical qualification remains absent. No decoder/request change is implied.

# Collected EBCM evidence recovery — December 10, 2026

The corrected EBCM request/response gate and exact artifact preservation are
already complete. This change closes a separate offline reporting gap: the
collector retains plan/child/parent/stage files, while the existing GUI reader
opens `.module.txt`. A completed result can now be recovered from its collector
archive without another vehicle request or a rebuilt executable.

## Implemented scope

`tools/recover_ebcm_evidence.py` uses Python's standard library only. It reads a
bounded ZIP in memory without extracting paths. The caller must select the exact
archive SHA256 and session nonce. Duplicate/non-flat/encrypted/oversized members,
duplicate JSON fields, source/provider/module/consent mismatches, absent durable
receipts, inconsistent stage chronology, failed/quarantined/unresolved outcomes,
dirty/truncated evidence, extra writes, invalid RX metadata and incomplete raw
record sequences are refused. It admits only the reviewed corrected runtime
0286aea7a15fd92e5573318821a97b0faa075944 and EBCM route. This is deliberately not
a universal worker/ZIP importer.

The tool correlates child/parent/stage copies, then writes the existing
`SavedEvidence` format using exclusive creation. It does not decode DTCs or
interpret raw status. The unchanged production C# evidence reader remains the
decoder and independently checks the recovered record stream. Output provenance
identifies the original archive hash, nonce and recorded runtime. It contains
recorded claims, not authenticated ECU identity or signed evidence. A malicious
author can forge internally consistent files and their hashes; this utility
does not establish independent physical truth. Raw API cleanup/process-exit
claims do not establish physical adapter release or explain laptop shutdown.

The original private archive stays unchanged:
`EBCM-Evidence-20261208-122548.zip`, 6,807 bytes, SHA256
`4add133c76a46553c67f7d84621e294d9f85d3579396e5015ce77cd902560363`,
Library `libfile_13d81edce09c81919960fa51ff8007be`. The old failed d5de session
in that archive is refused rather than relabelled as a successful read.

## Exact recovered output and new checks

Derived output:
`docs/evidence/ebcm-offline-recovery-20261210/owner-session-derived.module.txt`,
SHA256 `90efcc6f26ecd0d87c6334cf479670d0ea3cabbb868210a2596b99999700363b`.
It preserves both original raw frames and marks origin SavedEvidence. It is a
derived file, not the original collector archive or a new live report.

First/only Python check run: **19 focused cases PASS**. These include original
exact output, 17 rejection cases and exclusive-output/source preservation.
Mutations are synthetic; original owner bytes are not edited. Especially, RX
metadata/request/terminal substitutions made consistently across *all* saved
copies are rejected. Cross-copy equality alone is insufficient. Test source:
`tools/check_ebcm_recovery.py`; it requires the private original as an explicit
argument and does not publish that archive or owner-profile paths.

First/only new C# integration check: **PASS**, Release, 0 warnings/0 errors.
`Tests/modules/RecoveredEvidence.csproj` compiles the unchanged actual product
parser/evidence reader on .NET10.0.404/Linux. It verifies exact file/source hashes,
SavedEvidence origin, EBCM/source-format completion, B3902-00/rawD3, terminal,
historical/identity limitations and input preservation. Log retained beside the
derived file. Official SDK archive SHA512 was verified before extraction after
the previous local toolchain had been pruned. This is a targeted offline reader
check, not Windows GUI execution or an unchanged-suite repeat.

No C# product source, request, transport, release package or acceptance gate
changed. No Windows build/Actions, accepted tests, driver/provider/device/vehicle
operation, retry, recovery-marker reset, merge or sibling runtime edit occurred.
R35 and preserved R36 READFIX bytes remain immutable. PR33 remains Draft/unmerged.

## Use (offline only)

```text
python tools/recover_ebcm_evidence.py EBCM-Evidence-20261208-122548.zip --expected-sha256 4add133c76a46553c67f7d84621e294d9f85d3579396e5015ce77cd902560363 --nonce 890731f3fe0843e89822045a9ae16fe9 --output EBCM-20261208-recovered.module.txt
```

The supplied recovered file avoids requiring Python on the owner's laptop.
The existing module viewer's Open module evidence action accepts this format.
No physical-session controls or attempt receipts need changing. The actual
Windows reopen action has not been performed here; do not claim owner UI
acceptance from the C# reader check.

## Other-project intake and next coverage work

Current canonical registry and coordination were read; PR33 remains at the
documented preserved branch. The current Vgate main handoff (blob
3bada10a13336843558d92a2dd6c017487b45c52) now distinguishes GM standard-level
broadcast meanings for 0F9/1F5/4C9 from still-unqualified SRX physical values,
with 19D unresolved and 4C9 length conformance unresolved. These are useful
capture-review leads, not enhanced diagnostic request definitions. No new
decoder or field promotion is justified by this intake. Vgate continues to own
definition acquisition; no duplicate inquiry is sent. GDT's saved EBCM prototype
reuses this project's parser; this tool recovers this project's collector format
and adds no competing transport.

The bounded public AWD search found GM PI0703B, applicable to 2010–2012 SRX AWD,
which identifies the CCM diagnostic target and DTC suffixes. It supplies no
diagnostic CAN request address, read service or wire data dictionary. It cannot
authorize an AWD profile or infer a programming need for this vehicle.
[Original GM bulletin hosted by NHTSA](https://static.nhtsa.gov/odi/tsbs/2013/SB-10051945-7763.pdf).
No new admissible AWD address/decoder was recovered; no identifiers guessed.

Full-system coverage remains unfinished. Next module work must establish exact
applicable read requests and response definitions, then separately qualify new
functions. B3902-00/rawD3 is the recovered historical record; current/history
status interpretation remains unverified. No repeat snapshot is needed.
