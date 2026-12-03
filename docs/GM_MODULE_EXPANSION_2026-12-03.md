# GM module expansion — Part5, December 3, 2026 Eastern

Baseline: master4815301045b915633442a9737057e8bb2fc04212. Owner branch: feature/gm-readonly-module-expansion-20261203. Accepted R35 runtime51099eedba853f7680d4e2274322347872fbe0d2 and preserved packages remain unchanged. New candidate identifies itself as R36-development; it is not an accepted replacement or full-system scanner.

## Evidence and scope

CONFIRMED prior vehicle evidence: Vgate owner documents VGATE_MODULE_ROUTE_EVIDENCE_2026-11-09.md and VGATE_V01220_FIELD_ACCEPTANCE_2026-11-10.md, SRX-Data-Logger/codex/vgate-main-integration-20261202. Normalized original Car Scanner excerpt copied unchanged, SHA2560b12c6864ed7fe752bb1c949c362175c72ce52ab791a57474c6b9535c5fe2e86; original full log SHA2561c88ec41f2d4ba5a91a938bc065412e669087a33c088e22673a8582521f20f60. Source IDs and module names are observed app labels, not a newly authenticated J2534 module identification.

| Module | Request / A9 response | Exact request payload | Recognized response scope |
| --- | --- | --- | --- |
| BCM | 241 / 541 | 03 A9 81 12 00 00 00 00 | Eight-byte records, exact FF terminator; C0765-29/raw19 source fixture |
| EBCM | 243 / 543 | same | Five-byte records, exact F3 terminator; B3902-00/rawD3 source fixture |
| AFL | 249 / 549 | same | Exact eight-byte93FF and93FB terminal variants |
| Parking brake | 254 / 554 | same | Exact eight-byte93000000 terminal variant; code read only, no procedure or actuation |

Each request frame uses four CAN-ID bytes followed by the eight displayed payload bytes. A9 responses are direct GM CAN records, not ordinary ISO-TP packets; no flow-control inference is added. Negative18/19/1201 examples do not authorize new reads. No1202 request, clear/reset/security/routine/actuation/programming/memory-write/manual-send function is added. Raw status semantics remain UNVERIFIED. Empty mask12 is not an all-fault-clear result or proof of healthy components.

AWD, airbag, power-steering, HVAC, liftgate, dedicated TPMS pressure/IDs, new module identification, general live data and detailed-record wire definitions remain NOT IMPLEMENTED. Reuse the Vgate owner's definition acquisition lane; do not send duplicate inquiries or request ordinary scans to compensate for absent definitions.

## Source call-path inventory

| Entry | Request / response path | Reporting / boundary |
| --- | --- | --- |
| Vehicle tab Connect | VehicleTabForm.btnConnect_Click -> Initialize -> InitializeChannel -> bounded VIN monitor; selected managed CAN500k/11or29-bit | VIN09/02 or legacy22/F190 -> ProcessVinMessage -> IsoTpParser -> matching VIN callback; new central byte allowlist before Channel.SendMessage |
| Fuel trim tab | MainForm tab selection -> FuelTrimForm.StartListening -> bounded sessionPollGate -> BuildObdPidRequest -> SendDiagnosticMessage | ReceiveGate excludes competing reader; QueueScalarSample -> FuelTrimSampleState -> FuelTrimSessionReport CSV; reviewed six Mode01 requests only |
| Misfire tab | MainForm tab selection -> MisfireForm.StartListening -> Mode6DiscoverySession.Run -> Mode6Request.ToCanFrame -> SendDiagnosticMessage | ProcessFrame -> Mode6Response.TrySource -> IsoTpParser -> pending source/MID checks -> Accept -> Mode6Report; source-gated CTS through same central gate |
| VIN/Mode06 CTS | Matching first-frame callbacks -> J2534Manager.SendFlowControl -> SendDiagnosticMessage | Existing callers check response prefix/pending context; byte gate permits only legacy directed CTS target ranges; no new module CTS |
| Managed CAN capture | InitializeCaptureOnly -> CanListenerForm -> J2534CanFrameSource -> CanCapturePump/logger | Application TX denied by capture-only gate; adapter electrical ACK behavior unchanged |
| Native CAN capture | PrepareNativeCaptureOnly -> NativeOwnedCanSession -> NativeJ2534StdCallApi | Native binding imports seven receive/lifecycle exports and no PassThruWriteMsgs; independent existing lifecycle/provenance preserved |
| Chart Clear | FuelTrimForm.btnClearFuelTrims_Click | Clears local charts/report state only; old routine construction/send is commented out, not a reachable ECU command |
| Saved review tabs | SavedSessionReport / Mode6ReportFile -> disconnected review forms | No diagnostic send; file metadata claims do not authenticate ECU |
| New module evidence tab | MainForm constructor -> GmModuleReviewForm -> GmModuleEvidenceFile.Read -> GmModuleReply | No manager/provider/device construction, no physical handler; failed load clears previous evidence; export refuses input-file overwrite |
| New injected module seam | GmModuleReadSession.RunInjected -> route.RequireRequest + current permission/cancel -> one Send | Only offline test transport is supplied. No production J2534 module transport is bound. <=64reads,16frames/read,0–100ms requested slice,2s elapsed budget,128retained frames. A blocking injected callback itself is not forcibly preempted; these are not native/OEM timing guarantees. |

Only one application direct J2534-Sharp SendMessage call exists, in J2534Manager. It now materializes once, validates those exact bytes, then sends. No WriteMsgs/SendMessages/StartPeriodicMessage application path was found. Public Channel/third-party provider internals are not sandboxed by this application-level policy. Legacy29-bit support is preserved in the allowlist without claiming physical SRX applicability. Generic send cannot send the four new module requests; their separate exact-route policy is used only by the injected reader. PhysicalQualified=false and the live module UI control is disabled with no handler.

## Implemented behavior

GmModuleReply preserves original CAN header/payload, DTC suffix and raw status, distinguishes missing terminal, malformed/unknown variants, wrong responder, negative reply, invalid receive metadata, duplicate/data-after-terminal and capacity exhaustion. Partial DTC rows stay labeled partial. Injected reader sends once, refuses absent/revoked permission, ends on cancellation/failure and never retries automatically. No native resource cleanup is claimed because this seam owns no native resources.

GmModuleEvidenceFile defines a bounded UTF8 raw-evidence format (header, origin, recorded VIN/source/sourceSHA, module, RX header+payload/RxStatus rows). The reader computes its own fileSHA and redecodes raw rows. Origin accepts only SavedEvidence or Injected; forged physical-verification labels and unknown fields are rejected. Metadata is expressly a recorded claim. Four checked-in .module.txt files are DERIVED from the exact saved excerpt, not native J2534 captures. This is a new format; it does not imply direct import of every Vgate CSV or Car Scanner log.

## Verification and limits

First/only new core run: PASS84 checks, log docs/evidence/gm-modules-20261203/core-checks.log. This compiles and executes actual new production policy/parser/report/session code under .NET10.0.404 on Linux; no accepted suite, native provider or vehicle operation. A subsequent defensive timeout clamp (nonnegative read slice) was statically reviewed and included in the successful complete-source compile; the84check run preceded that one-line clamp. No repeated84check result is claimed.

Complete production C# source compile against net481 references: PASS,0errors,2unused existing designer-field warnings. Local check intentionally excludes WinForms resource embedding and is not a runnable Windows product build. Initial local check FAILED—HARNESS because its temporary SDK project omitted original System.IO.Compression reference; corrected temporary project imports all original references and succeeds. Both compile logs retained. SDK official archiveSHA512 verified before extraction; package refs restored. Two raw-URL retrieval404s were resolved using connected GitHub exact-file retrieval; normalized source hash matched before tests.

Actual Windows product/resources and new WinForms UI require the one focused gm-module-review workflow. Existing baseline is skipped for [gm-modules] commits to avoid accepted-suite repeats. Windows job compiles the product and new UI harness, checks absence of registered providers, opens four derived evidence files, checks raw EBCM display/provenance/export/source preservation/failed-load clearing/reload/disabled physical control and captures screenshot. It constructs no J2534Manager. No duplicate core suite or R35/R34/R33/vehicle acceptance is run.

Current scope is SOFTWARE IMPLEMENTATION / OFFLINE QUALIFICATION, not installed module support. Remaining: successful actual Windows result, independently reviewed native A9 transport/session/filter binding and cleanup, module identity/data definitions, then narrowly authorized configuration-specific physical qualification of new functions only. Full-system objective remains OPEN. No merge, replacement accepted executable, driver action, vehicle scan or parking-brake procedure is requested by this checkpoint.

Local new UI harness also compiles against the production assembly/net481 references (no GUI execution on Linux). First reference-discovery attempt FAILED—HARNESS because two native EnterpriseServices DLLs were included as managed references; narrowed to the five required managed framework references, then PASS. Workflow YAML files parse successfully. Neither compilation issue was an application/test assertion failure.

## Actual Windows result — CONFIRMED PASS

First/only focused Windows run47181796378/job144522792507 at source3641d87b8e7cc9793298ed05e26b3c96aa97c5db SUCCESS. Actual product/resource build and new UI harness compile succeeded. PASS12 actual WinForms checks; raw log inspected, screenshot visually reviewed. RegisteredProviders=0; no manager/provider/device/vehicle operation. Product has the same two existing unused designer-field warnings. No old accepted suite, core84check replay, R35 scan or second hosted build. Windows baseline47181796240 and unrelated Mode06 report47181796172 SKIPPED.

Offline evidence artifact15762664886:32795bytes/SHA256d77bdbc0bd40bd848debadc95bedfa2ce69bbb6ab8fbc6f0dd999f2692626c28, saved unchanged as windows-evidence.zip here under docs/evidence/gm-modules-20261203; independent SHA256 and ZIP CRC PASS. Runtime artifact15764110450:1949280bytes/SHA256b9ef65a6c0fde6c1e7d6e2f55667b0caf983fd93654ec5aa6055a7fa0a2a7575, independent SHA256/CRC PASS; contained development EXE78b3cbafb0398b1edfa0b2cd9b4deadcbf58336d91019a470d0fa7439af65e48 matches Windows hash evidence. It is a development artifact, not an accepted R35 replacement or owner-install instruction.

DraftPR33: https://github.com/bmcleid/J2534Diag-Independent/pull/33, unmerged. This closes the new OFFLINE implementation/UI subgate only. A production native A9 module transport/session/filter/cleanup path is not bound or qualified; physical control remains disabled. New module identity/live data definitions and AWD remain unresolved. Continue those software/evidence tasks; obtain a narrowly scoped owner-present qualification authorization only once a concrete new physical path is ready.
