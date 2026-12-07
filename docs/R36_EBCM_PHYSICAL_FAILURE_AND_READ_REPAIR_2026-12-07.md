# Actual EBCM attempt audit and partial-read repair — December 7, 2026 Eastern

## CONFIRMED facts
Original owner ZIP EBCM-Evidence-20261207-180053.zip,3373bytes,SHA256debdc879b23b3aea3de580686237df68de5162975676115c55fec6ef492fc430. Original stays private at Librarylibfile_d3dbc6d8ef188191a34091c4258500eb; no duplicate/public raw owner-path publication. All6members/ZIPCRC, plan/child/parent/stage correlation and per-member hashes verified in owner-session-audit.json. Nonceffdd3939100842ce90c7198fc7e1cc94; runtime/source d5de1fa1afb1572aef4128a041cf6a5e1372a35d; workerPID13348. Registered EBCM path, correct VIN/consent attestations and exact reviewed TOPDONV1.17hash recorded. Owner explicitly confirmed readiness; the single permitted attempt is consumed.

Native write status0/count1, frame0000024303A9811200000000. Blocking read requested16slots/100ms (source), returned status9/count2. Retained rejected bytes exactly0000054381B90200D3 and0000054381000000F3,size9each. These match the existing source-observed EBCM B3902-00/rawD3 and terminal format; D3 current/history semantics remain unverified. No ECU identity authentication or mechanical diagnosis inferred.

Actual session22:58UTC/17:58Eastern: consent22:58:24.7500828; attempt consumed26.5196843; FactoryENTER27.3776577/RETURNED32.5201343; Open0at32.8444239,Connect0/Filter0; predrainempty32.8727081; rejected read33.0660217; StopFilter0,Disconnect0,Close0; UnloadSucceeded33.4471464. These are host UTC timestamps, not bus-latency guarantees. Parent and child agree OutcomeTransportError,RawFramesempty,APIcleanupSucceeded,Quarantinedfalse,ChildExitedtrue. This is a FAILED physical qualification, not no-response evidence. API cleanup success/exit does not prove physical adapter release. Both attempt/launch receipts remain preserved; no retry/marker deletion.

## CONFIRMED software defect and correction
NativeGmModuleApi.ReadFrames accepted nonzero timeout only with count0. This rejected legitimate partial blocking reads before validating their messages. SAE J2534-1 DEC2004 sec7.2.5/Figure12 expressly permits ERR_TIMEOUT when fewer messages than requested were read, with actual count returned; manufacturer API documentation agrees. The original compiled-fake timeoutdata test expected rejection too. That test expectation was wrong and is corrected; passing old tests did not establish proper API semantics here.

Repair admits only status9 partial nonempty batches with a positive bounded timeout and fewer-than-requested count. Existing count/ABI bounds,protocol5,flags,extra-data,size,indication and downstream responder/record/terminal gates still apply. Overflow,buffer-empty with messages,other error statuses,zero-timeout data and contradictory full-count timeouts fail closed. Every in-bounds slot now journals protocol,RxStatus,TxFlags,timestamp,size,extra index and bounded raw bytes BEFORE status or frame rejection. No request/address/rate/count/cleanup/consent/retry budget changed. Physical release remains blocked in the ordinary repair build.

Important limitation: the old rejection branch did not log ProtocolID/RxStatus/TxFlags/Timestamp/ExtraDataIndex for these two frames. Missing metadata cannot be invented; their shape alone cannot retroactively establish a fully accepted read. Original failure remains immutable. New offline replay uses explicitly SYNTHETIC valid metadata to test the fix, not to relabel the physical session.

Primary sources inspected:
- SAE-authored J2534-1 DEC2004 sec7.2.5 andFigure12: https://netcult.ch/elmue/HUD%20ECU%20Hacker/J2534%20PassThrough.pdf (mirror of primary standard text).
- Manufacturer ScanDoc/Quantex PassThruReadMsgs4.04/5.0: https://scandoc.org/en/develop/j2534/pt_readmsg.html (timeout-with-partial-count description and examples).
- https://quantexlab.ru/en/develop/j2534/pt_readmsg.html corroboration.

## Verification status
Local21focused read-batch cases PASS: exact retained payload shape with synthetic valid metadata;normal/empty behavior;partial timeout;overflow/count/status contradictions;malformed protocol/RX/TX/extra/size/null/short buffer/second slot;indication handling;wrong responder;journal failure. Final-source product net481crosscompile PASS2existing designer warnings; actual updated NativeWindows harness crosscompile PASS. Official SDK10.0.404archiveSHA512 verified after environment pruning; no uninterrupted local-workspace claim.

Pending ONE focused Windows job: reuse exact already-qualified compiled fake eb21a5d4f51ed9777e92d79b731815fab4b6908f63cd02df3f341b2d2fc27e9d, run only changed timeoutdata/EBCM native case. Do not rebuildCfixture or repeat24oldnative/84core/12GUI/session/R35gates. No second physical session, newlivepackage, parking-brake operation, merge or acceptedR35replacement. Full-system objective remains open. Current sibling GDTstaticproviderpass is separate and its approval/result must not be borrowed. Vgate owns definitions; this transport correction adds no guessed field definitions.
