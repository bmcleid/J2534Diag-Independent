# Worker pipe bootstrap repair

First Windows qualification run 47426822746, job 145369398509, source bbf40a432e44dae491adf10e331913fba13f4825: product and harness compiled; provider binding passed 8 assertions. Normal worker failed before native access because Console.OutputEncoding called a console API in a WinExe with redirected pipes (invalid handle). Supervisor rejected the result and retained the dirty marker. This is an application failure.

Repair: initialize explicit UTF-8 pipe streams inside the worker exception boundary. Local all-source net481 compile passed with zero errors and two existing unused designer warnings. Pending Windows cases only: normal, physicaldenied, cooperative, hang, crash, forged, flood, ui, hostclose. Binding is reused; earlier 16 and approved remaining 12 local checks are not rerun. PhysicalQualified remains false.

Original failed artifact 15889729511: 2,055,686 bytes; SHA256 bdd39989363bb68de0b91785b287327ad6b314a910c2b39392562005863b6cbb. Original ZIP retained beside this record.
