## December 11 correction — 4C9 field length

The earlier length-conformance concern below is superseded: Vgate source review 6a242b6, docs/VGATE_4C9_FOUR_BYTE_DECISION_2026-12-11.md, confirms the reserved16-bit field starts at byte2 and ends at byte3. All defined fields fit four bytes. No missing-byte4/revision blocker remains. Temperature stays provisional because independent SRX physical qualification remains absent. No decoder/request change is implied.

# Cross-project evidence intake — December 5, 2026 UTC

Owner instruction: actively review sibling SRX projects for information useful to J2534Diag and the full-system read-only objective. This is a standing development input, not background monitoring. Review the shared index, active registry, coordination and relevant owner handoffs at session startup and before new transport, module, decoder or release work. Check working branches as well as default branches: recent Vgate and OneApp findings are not all merged.

## Reviewed sources and disposition

| Project | Source actually reviewed | Useful finding | J2534Diag disposition / evidence boundary |
|---|---|---|---|
| Vgate | SRX-Data-Logger/codex/vgate-main-integration-20261202: VGATE_CURRENT_HANDOFF.md; VGATE_TRANSMISSION_DEFINITION_REVIEW_2026-11-30.md; VGATE_SRX_COMPATIBILITY_PROVENANCE_2026-12-04.md | Four prior source-observed BCM/EBCM/AFL/parking-brake A9 routes already reused. New Traverse2012 7E2/7EA1991 and Terrain2013 7E2/7EA1940 examples provide closer donor evidence. Published1941/1942 widths/scales conflict. Simulator comments identify E38/E67 A2L origin, with internal-versus-wire representation distinctions. | Preserve positive replies and candidate meanings; do not label unproved applicability as incompatibility. Do not import /4 or /8 shaft-speed equations, TFP states, new addresses or simulator metadata as SRX definitions. Exact installed controller applicability and invalid/population semantics remain UNVERIFIED. Vgate owns further definitions/ETI acquisition; reuse results rather than duplicate inquiries. |
| OneApp | SRX-PC-Scanner/feature/oneapp-startup-deadline-20261204: docs/ONEAPP_STARTUP_DEADLINE_REPAIR_2026-12-04.md, plus current registry | Whole native startup incorrectly shared a2s PID timeout. Corrected15s startup allowance and native-stage timing are software/fake-qualified; actual slow TOPDON stage remains unresolved. | Carry separate acquisition/read/supervisor budgets and before/after timing into future module UI release design. J2534Diag already starts its read deadline after acquisition and has parent supervision; do not copy15s as an OEM requirement or infer its transport qualified from OneApp. No repeat physical session. |
| GDT | GDT_Bullet8_Registered_Hookup_Qualification_2026-12-03.md, Library libfile_ba5e030f5f388191bd0daa0743177659; full report read | Static registration/file review without provider load; consumed per-session consent; independent child reinspection; plan/raw/stage/process outcome preservation; active/ended/unresolved UI distinction. | Use these as design/review criteria for the still-pending J2534Diag public registered-session controls. Existing J2534Diag worker is separately fake-qualified; GDT physical authorization and results do not transfer. No runtime copied and no GDT acceptance borrowed. |
| GM ECU Simulator | Part6 handoff libfile_0ad87203409c819190d14ff58aae18ff, v16, current recovery/application-extension sections; Vgate's newer catalogue provenance review | Preserved aa0c8f02 synthetic exchange recovery package; app-integration PhaseB remains OPEN. Independent native client is not actual app integration. Catalogue provenance/representation limits remain material. | Potential future explicit virtual-transport app integration, subject to source review and a new finite discriminator. Do not replace the current pinned fake, rerun accepted suites, register a provider or treat a simulator value as an OEM dictionary. No application integration is claimed. |
| Shared project/preservation | Current Shared Index (initial55lines), Active Work Registry and Cross-Track Coordination, plus simulator preservation receipt | Exact artifacts/toolchain identity, failures and per-track hardware consent must remain distinct. Lost historical bytes were superseded by an identified replacement, not relabelled. | Keep exact tested artifacts and failure records as already preserved on PR33; future source changes get only necessary focused verification. Check current ownership/approvals before hardware work; never infer concurrent adapter use is permitted. |

## Source links

- [Vgate current handoff](https://github.com/bmcleid/SRX-Data-Logger/blob/codex/vgate-main-integration-20261202/docs/VGATE_CURRENT_HANDOFF.md)
- [Vgate compatibility report](https://github.com/bmcleid/SRX-Data-Logger/blob/codex/vgate-main-integration-20261202/docs/VGATE_SRX_COMPATIBILITY_PROVENANCE_2026-12-04.md), blob e7f41103acd6ec3e3595b4c10cb5135358d15bc1. This intake reviews its evidence; it does not independently re-execute the donor or licensed-PDF research.
- [OneApp repair](https://github.com/bmcleid/SRX-PC-Scanner/blob/feature/oneapp-startup-deadline-20261204/docs/ONEAPP_STARTUP_DEADLINE_REPAIR_2026-12-04.md)
- [GDT qualification report](https://chatgpt.com/library?file_id=libfile_ba5e030f5f388191bd0daa0743177659&account_id=personal)
- [Simulator current handoff](https://chatgpt.com/library?file_id=libfile_0ad87203409c819190d14ff58aae18ff&account_id=personal)
- [Registry](https://github.com/bmcleid/SRX-PC-Scanner/blob/main/docs/SRX_ACTIVE_WORK_REGISTRY.md)
- [Coordination](https://github.com/bmcleid/SRX-PC-Scanner/blob/main/docs/SRX-SCANNER-CROSS-TRACK-COORDINATION.md)

## Next implementation criteria

Before implementing public module-session controls, compare against GDT static review/consent consumption, OneApp startup diagnostics and J2534Diag's own worker supervision/evidence guarantees. Keep physical release blocked until the concrete changed path has its own appropriate offline qualification and later scoped actual qualification. Definitions may advance one field/module at a time when evidence supports it; unrelated reporting/UI work need not wait for all TCM fields.

Before each new module/decoder, read the latest Vgate ledger and retain provenance at the separate addressing, service, byte-layout, physical conversion and installed-configuration layers. Source-observed request routes are not authenticated installed-module identity. Raw status values and empty mask12 are not a fault-free verdict. AWD remains unresolved.

This intake found useful newer research, but no newly admissible SRX module address or physical decoder. Accepted R35 scope stays complete; full-system objective stays open. No build/test/Actions/vehicle/adapter operation, sibling runtime edit, external message, merge or accepted release replacement was performed for this documentation review.
