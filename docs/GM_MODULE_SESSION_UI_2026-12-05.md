# GM module session software milestone

Owner Part5, feature/gm-readonly-module-expansion-20261203, DraftPR33. R35/master and preserved accepted artifacts unchanged. Current source completes static registered-provider review, an expiring one-session consent path, EBCM/BCM/AFL target controls, saved plan/outcome, active/ended/unresolved status, cooperative Stop/deferred Close and non-destructive recovery inspection. PhysicalQualified remains false: the default Start control cannot launch a physical worker. No actual TOPDON/provider/adapter/vehicle operation. No parking-brake UI target/procedure or guessed definitions.

Static review reads only registration/file bytes and never loads a provider DLL. Fresh review expires after60seconds, is invalidated by target changes/review failure, and is consumed before launch/revalidation. All four confirmations are required. The worker envelope binds reviewed provider path/hash; child independently compares its newly captured registration/file before native construction. Existing native allowlist/lifecycle and worker supervision remain the only device path. Parent consumes a nonce durably across supervisor instances before launching; failed attempts are not automatically reusable.

Plans under LocalAppData/J2534Diag/ModuleWorkers/Registered/<nonce>.plan.json identify build, owner-attested VIN and request/consent. Corresponding .outcome.json is written before deferred Close; worker raw/stage files remain in the same provider-scoped directory. Native lease stays provider-scoped, not per-session. Dirty markers/unknown cleanup or outcome-persistence failure block another session. Recovery shows evidence location and blocked state; it cannot clear markers, reset, reconnect or claim actual hardware release. Review is consumed on clean completion too.

## Local checks

20new pure controller checks PASS (no DLL load/native calls): confirmation boundaries, fixed targets, plan/outcome, review consumption/expiry/drift, duplicate session, dirty-marker inspection and persistence-failure handling. Added nonce guard checked by2new pending-only checks PASS; prior20NOT rerun. Actual all-product-source net481crosscompile PASS2existing unused designer warnings; actual new Windows harness crosscompile PASS0warnings/errors. Resources/Windows execution not established by local compilation.

Failures retained: initial no-restore product compile FAILED INFRASTRUCTURE MSB3644 missing reference-assembly cache; dependency restore repaired it, next compile passed. First additional nonce harness compile FAILED HARNESS CS0136 request/marker variable shadowing; corrected nonce-specific names, pending-only build/run passed. No whole-history all-green claim. Prior WorkerCore/native/GUI/capture suites reused without rerun.

## Pending Windows gate

One new focused Windows job will reuse the exact previously qualified fake DLL, not rebuild Cfixture. Three changed-entry scenarios: actual new controls to real product fake worker/report; actual Stop into blocked cleanup/recovery; actual Close waits for controller evidence disposition. Default production release denial, target/review/consent and session status checked through actual WinForms controls. This is qualification of the software path only. Exact artifacts/logs/screenshots and final result must be inspected and preserved before completion. No merge or accepted release replacement.
