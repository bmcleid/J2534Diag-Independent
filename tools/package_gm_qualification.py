"""Package exact Windows-tested standalone module qualification outputs, no build."""
import hashlib,json,pathlib,shutil,sys,zipfile
module=sys.argv[3] if len(sys.argv)>3 else "EBCM"
if module not in ("EBCM","BCM"): raise ValueError("No reviewed qualification package profile")
source=pathlib.Path(sys.argv[1]);dest=pathlib.Path(sys.argv[2]);dest.mkdir(parents=True,exist_ok=False)
files=['J2534Diag.exe','J2534Diag.exe.config','J2534-Sharp.dll','Newtonsoft.Json.dll']
manifest={}
for name in files:
    data=(source/name).read_bytes();(dest/name).write_bytes(data);manifest[name]=hashlib.sha256(data).hexdigest()
(dest/'SHA256.json').write_text(json.dumps(manifest,indent=2)+'\n')
(dest/'Launch-Qualification.ps1').write_text('''$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$manifest = Get-Content (Join-Path $root 'SHA256.json') -Raw | ConvertFrom-Json
foreach ($item in $manifest.PSObject.Properties) {
  $path = Join-Path $root $item.Name
  if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $item.Value) { throw ('Package identity mismatch: '+$item.Name) }
}
Write-Host 'PASS package hashes. Opening standalone EBCM qualification UI; no provider/device operation until explicit review and Start consent.'
Start-Process -FilePath (Join-Path $root 'J2534Diag.exe') -WorkingDirectory $root
''')
(dest/'Collect-Evidence.ps1').write_text('''$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA 'J2534Diag\\ModuleWorkers\\Registered'
if (-not (Test-Path -LiteralPath $root)) { throw 'No module session evidence folder exists.' }
$files = @(Get-ChildItem -LiteralPath $root -File | Where-Object { $_.Name -ne 'provider.lease' })
if ($files.Count -eq 0) { throw 'No session evidence files found.' }
$zip = Join-Path $PSScriptRoot ('EBCM-Evidence-'+(Get-Date -Format 'yyyyMMdd-HHmmss')+'.zip')
if (Test-Path -LiteralPath $zip) { throw 'Choose a new evidence filename; existing evidence will not be overwritten.' }
Compress-Archive -LiteralPath $files.FullName -DestinationPath $zip
Write-Host ('Evidence saved: '+$zip)
''')
(dest/'READ-ME.txt').write_text('''J2534Diag EBCM qualification READFIX candidate — NOT physically accepted. R35 stays unchanged.
Corrects partial-timeout batch handling and retains full native metadata. Prior failed attempt remains preserved.
This standalone build permits ONE EBCM/ABS A9 mask12 snapshot attempt per build. No polling, retry, other module, clear/reset/program/security/routine/actuation/manual-send operation. General PhysicalQualified remains false. Do not use this as an accepted full-system scanner.

Use the owner's established Windows11 / TOPDON RLinkX3 / V1.17 AMD64 configuration. Park safely, transmission PARK, ignition RUN, engine OFF. No parking-brake operation requested. Exactly one intended RLink; all other diagnostic apps closed (including OneApp/GDT/Vgate sessions). Do not start without owner-present scoped authorization.

Extract the whole ZIP. Run powershell -NoProfile -ExecutionPolicy Bypass -File .\\Launch-Qualification.ps1. Opening UI does not open a device. Review registered provider; require exact pinned V1.17 SHA2560f72cc582305d358aa935ff5fca7264bfebbae7636891f24755bc0fcbdf12b95. Review confirms file/registration only, not adapter/ECU identity. If refused, stop and preserve the message; do not reinstall, edit the registry or substitute another DLL.

Select EBCM (only choice). Only after physical readiness/authorization, check all four confirmations and click Start one snapshot ONCE. At most one exact raw-CAN request: 0000024303A9811200000000, expected source543. Parent maximum30s; request window2s after acquisition. One attempt is consumed even if it fails. No automatic reconnect/retry. Observe outcome and any warning; do not interpret raw status or an empty mask12 as fault-free.

Stop requests cancellation. If the worker cannot finish, termination does not prove vendor release; retained cleanup/evidence blocks must not be deleted. Recovery inspection is read-only. Close waits for worker disposition. If exit stays unresolved, do not reconnect or force another test; preserve what is available and report the state.

Session evidence: %LOCALAPPDATA%\\J2534Diag\\ModuleWorkers\\Registered. After the worker ends, export the visible review when available. Run powershell -NoProfile -ExecutionPolicy Bypass -File .\\Collect-Evidence.ps1 and provide the resulting ZIP with the observed result. The collector reads evidence only, excludes the locked lease file, and does not clear any block. A plan VIN is owner-attested, not authenticated ECU identification.
''')
if module=="BCM":
    p=dest/'Collect-Evidence.ps1';p.write_text(p.read_text().replace('EBCM-Evidence-','BCM-Evidence-'))
    p=dest/'READ-ME.txt';text=p.read_text().replace('EBCM/ABS','BCM/body').replace('EBCM','BCM').replace('READFIX candidate','candidate').replace('R35 stays unchanged.','R35 and accepted EBCM READFIX stay unchanged.')
    text=text.replace('Corrects partial-timeout batch handling and retains full native metadata. Prior failed attempt remains preserved.','Uses the existing partial-timeout handling and full native metadata. Prior EBCM evidence remains preserved; this is a separate BCM-only candidate.')
    text=text.replace('0000024303A9811200000000','0000024103A9811200000000').replace('expected source543','expected source541')
    p.write_text(text)
archive=dest.with_suffix('.zip')
with zipfile.ZipFile(archive,'x',zipfile.ZIP_DEFLATED) as z:
    for p in sorted(dest.iterdir()):z.write(p,p.name)
print(json.dumps({'package':str(archive),'bytes':archive.stat().st_size,'sha256':hashlib.sha256(archive.read_bytes()).hexdigest(),'manifest':manifest},indent=2))
