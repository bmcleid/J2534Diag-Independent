# J2534Diag independent Windows preview

**Current acceptance — December 3, 2026:** actual R35 owner-PC/RLink/SRX Mode06 reception, all12result records, numeric cylinder6display and successful stop/disconnect/export are now confirmed. [Actual owner acceptance](docs/R35_OWNER_PHYSICAL_ACCEPTANCE_2026-12-03.md). The original six-item practical acceptance workstream closes at the documented capabilities and limits; no further scan or build is required.

**Current acceptance:** [Final practical acceptance record — December 2, 2026](docs/J2534DIAG_FINAL_PRACTICAL_ACCEPTANCE_2026-12-02.md). It reconciles the original six-item checklist, demonstrated capabilities, exact accepted builds, limitations, usage and recovery.

**R35 is the latest accepted correction, including the focused actual managed Mode06/report/stop/disconnect workflow. R34/R33/R30 remain fallbacks.** Existing R33/R34 scalar qualification, prior R35 offline boundary validation and new actual R35 results retain their distinct evidence. No universal driver/vehicle qualification is claimed. No new download, installation, launch or scan is required by this closeout.

This independent workstream is separate from OneApp, Vgate, GenericDiagnosticTool and GM ECU Simulator.

## Accepted capabilities

- CAN Listener capture/import preserves source provenance, accounting and explicit overflow/loss limits. Direct-native/current-provider compatibility remains qualified only by its recorded evidence.
- Six standard Mode01 channels provide source-aware scalar display/history and Schema2 CSV evidence. Actual R34 original response bytes match all 681 exported observations. This does not establish independent sensor calibration or whole-bus losslessness.
- Bounded Mode06 discovery requests advertised implemented monitors and preserves results, unknown interpretation, negative/timeout/ignored outcomes. This SRX report advertises A2–A7, not A8/A9. GM history/last-current reporting-period fields are not instantaneous live misfire counters or a mechanical diagnosis.
- R35 corrects the retained A7 timing boundary with a bounded 500 ms result wait, availability still 300 ms and request/source/session guards retained. Exact original-payload production UI/export acceptance passed offline; a separate actual R35session now confirms all12accepted records and owner-visible cylinder6values. The physical run does not recreate the >300ms late boundary.
- Scalar saved-session and Mode06 saved-report review work offline. Close/save/retained-resource/retry behavior retains its recorded software coverage; actual R33/R34 manual disconnect/export success is separately verified.

## Offline use

Use a complete extracted accepted package on Windows with .NET Framework 4.8.1. Development tools are needed only to build source.

1. Launch `J2534Diag.exe` disconnected, keeping all supporting files together.
2. For this application's sixteen-column Schema2 scalar CSV, choose **Saved session → Open saved session…**.
3. For a `.mode6.json` report, choose **Misfire Monitor → Open Mode06 report…** while disconnected.
4. Inspect filters, search, original source records and selected-record details. Synthetic examples are demonstrations; recorded exporter/VIN/hash fields are claims. File SHA-256 identifies the actual opened bytes.

## Connection modes and evidence limits

Vehicle use is a separate operation. The demonstrated managed configuration used the registered ArtiDiag RLink / TOPDON V1.17 x64 DLL, Original J2534-Sharp receiver and 11-bit CAN/500 kbps. The provider's displayed name is not the application version.

Active Connect can send VIN requests; active Fuel Trims can issue Mode01 requests; active Misfire Monitor can perform bounded Mode06 discovery and flow control. Capture-only suppresses application diagnostics but does not prove electrical silence/no CAN acknowledgements. Native preparation checks the DLL; the provider opens later at CAN Listener Start.

Clear Charts clears local history, not vehicle DTCs or adaptation. Programming, actuation, DTC clearing and proprietary TCM/TFP interpretation are outside accepted capability claims. The final record lists experimental/native behavior, reporting-period meaning, bounded retention, unavailable/zero distinctions and timing limits explicitly.

## Exact builds and recovery

Accepted packages and adjacent checksums are in `preserved-builds/j2534diag/`; master retains R30–R35.

| Role | ZIP SHA-256 |
| --- | --- |
| R35 software correction | `1cc15d677bb6bb1226bb76fae256def6b63490f536ee5773cc4cb9798eecb38d` |
| R34 known physical fallback | `6c88b776c46c04f943186f075b5a5437c8284f4fa750dca3fcc940a487cfb0f1` |

When recovery is needed, retrieve the exact versioned ZIP/checksum, verify identity, extract into a separate version directory with its dependencies, verify the EXE identity and start disconnected. Do not overwrite a running application or relabel a new rebuild as an accepted historical artifact. Exact sizes, EXE hashes, older fallbacks, original preserve/merge commits and save-failure instructions are in the [final acceptance record](docs/J2534DIAG_FINAL_PRACTICAL_ACCEPTANCE_2026-12-02.md) and [preservation procedure](docs/BUILD_PRESERVATION.md). External mirrors were not refreshed by this closeout.

## Maintained source and history

Use `master` and follow `AGENTS.md` and the shared coordination records. PR #31 integrated the reviewed R33 history; PR #32 integrated R34/R35 source and original preservation commits at `4ffb4d7813328959c081eac9af6a55c0b4592e35`. Current source remains the accepted R35 runtime inputs plus documentation/evidence/preservation updates.

The 29 historical Draft PRs remain archival/incorporated records, not missing runtime merges. Their optional closure and retained historical test branches do not require a new executable or vehicle test. The [current handoff](docs/NATIVE_GUI_PREVIEW_HANDOFF_2026-10-26.md), [bullet 5 defect ledger](docs/BULLET5_DEMONSTRATED_DEFECT_CLOSEOUT_2026-12-02.md) and dated acceptance records preserve earlier successes, failures and limitations.

Building source requires Visual Studio 2022, the .NET Framework 4.8.1 targeting pack and restored NuGet dependencies. See the repository license for terms.
