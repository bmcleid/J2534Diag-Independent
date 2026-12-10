"""Offline recovery of corrected R36 EBCM collector evidence; never opens a device.

Checks consistency, not authenticity. Output uses the existing SavedEvidence
format, whose C# reader independently parses the raw records. No DTC decoder,
live transport, current/history status interpretation or recovery reset here.
"""
import argparse
import datetime as dt
import hashlib
import io
import json
from pathlib import Path
import re
import sys
import zipfile

BUILD = "0286aea7a15fd92e5573318821a97b0faa075944"
VIN = "3GYFNEE31CS519173"
PROVIDER = "0f72cc582305d358aa935ff5fca7264bfebbae7636891f24755bc0fcbdf12b95"
WRITE = "NativeWrite status=0 count=1 frame=0000024303A9811200000000"
TERMINAL = "0000054381000000F3"
LIMIT = 1024 * 1024


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def object_pairs(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, "Duplicate JSON field")
        result[key] = value
    return result


def utc(value):
    require(isinstance(value, str) and re.fullmatch(
        r"\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{7}Z", value), "Invalid recorded UTC")
    return dt.datetime.fromisoformat(value[:-2] + "Z")


def recover(archive, expected_sha256, nonce):
    """Return existing-format text plus deidentified audit; do not modify input."""
    require(re.fullmatch(r"[0-9a-f]{64}", expected_sha256 or ""), "Require exact archive SHA256")
    require(re.fullmatch(r"[0-9a-f]{32}", nonce or ""), "Require explicit session nonce")
    require(0 < len(archive) <= LIMIT, "Archive exceeds bounds")
    digest = hashlib.sha256(archive).hexdigest()
    require(digest == expected_sha256, "Archive SHA256 mismatch")
    with zipfile.ZipFile(io.BytesIO(archive)) as z:
        entries = z.infolist()
        names = [e.filename for e in entries]
        require(1 <= len(entries) <= 64 and len(set(names)) == len(names), "Ambiguous archive members")
        require(all(re.fullmatch(r"[A-Za-z0-9_.-]{1,180}", n) for n in names), "Non-flat archive member")
        require(sum(e.file_size for e in entries) <= LIMIT and
                all(0 <= e.file_size <= 65536 and not e.flag_bits & 1 for e in entries), "Member exceeds bounds/encrypted")
        # Read/CRC-check all bounded members without extracting any paths.
        members = {e.filename: z.read(e) for e in entries}

    def text(name):
        require(name in members, "Required evidence member missing: " + name)
        return members[name].decode("utf-8-sig", errors="strict")

    def obj(name):
        value = json.loads(text(name), object_pairs_hook=object_pairs,
                           parse_constant=lambda _: require(False, "Non-finite JSON"))
        require(type(value) is dict, "Expected JSON object")
        return value

    plan = obj(nonce + ".plan.json")
    outcome = obj(nonce + ".plan.json.outcome.json")
    child = obj(nonce + ".worker-output.txt")
    stages = text(nonce + ".worker-output.txt.stages.txt")
    request = plan.get("Request")
    require(type(request) is dict, "Missing plan request")
    require(plan.get("Build") == child.get("SourceCommit") == BUILD, "Unreviewed runtime")
    require(plan.get("OwnerAttestedVin") == request.get("Vin") == VIN, "VIN claims disagree")
    require(request.get("Format") == "J2534Diag.ModuleWorker/1" and
            child.get("Format") == "J2534Diag.ModuleWorkerResult/1", "Wrong schema")
    for key, value in {"Nonce": nonce, "Origin": "Registered", "Module": "EBCM"}.items():
        require(request.get(key) == child.get(key) == value, "Session identity mismatch: " + key)
    require(all(request.get(k) is True for k in
                ("ReadConsent", "SingleAdapterObserved", "OtherAppsClosed", "EngineOffObserved")), "Recorded conditions absent")
    require(request.get("ReviewedProviderSha256") == PROVIDER and
            request.get("ReviewedProviderPath") == r"C:\Program Files (x86)\TOPDON\ArtiDiagVci\PassThru464.dll" and
            request.get("FixturePath") == request.get("FixtureSha256") == "", "Provider claims unreviewed")
    require(outcome.get("Reply") == child and outcome.get("DiagnosticText") == stages, "Saved copies disagree")
    require(outcome.get("Outcome") == child.get("Outcome") == child.get("ReadOutcome") == "SourceFormatComplete",
            "Incomplete/failed session cannot be promoted")
    require(outcome.get("Quarantined") is False and child.get("Quarantined") is False and
            outcome.get("ChildExited") is True and outcome.get("Error") == "" and
            child.get("Cleanup") == "Succeeded", "Cleanup/exit unresolved")
    require(type(child.get("ProcessId")) is int and child["ProcessId"] > 0, "Invalid recorded PID")
    require(not any(n == nonce + ".dirty" or n.startswith(nonce + ".") and "truncat" in n.lower()
                    or n.endswith(".dirty") for n in names), "Dirty/truncated archive")
    consent = utc(request.get("ConsentUtc"))
    attempt = utc(text("EBCM-qualification-" + BUILD + ".attempt-used"))
    launch = utc(text(nonce + ".launch-used"))
    require(consent <= attempt <= launch and (launch - consent).total_seconds() <= 60,
            "Recorded consent/receipt times inconsistent")
    lines = stages.splitlines()
    require(1 <= len(lines) <= 512 and all(len(s) <= 9200 for s in lines), "Stage log exceeds bounds")
    times = [utc(s.split(" ", 1)[0]) for s in lines]
    require(all(a <= b for a, b in zip(times, times[1:])) and launch <= times[0] and
            (times[-1] - launch).total_seconds() <= 30, "Recorded stage chronology inconsistent")
    trace = child.get("Trace")
    require(type(trace) is list and all(type(s) is str for s in trace) and
            [s.split(" ", 1)[1] for s in lines] == trace, "Stage trace disagreement")
    require([s for s in trace if s.startswith("NativeWrite")] == [WRITE], "Not exactly one reviewed write")
    expected_start = ["Factory ENTER", "Factory RETURNED", "Open ENTER", "Open=0", "Connect ENTER",
                      "Connect=0", "Filter ENTER", "Filter=0", "PreWriteDrain=0"]
    expected_end = ["StopFilter ENTER", "StopFilter=0", "Disconnect ENTER", "Disconnect=0",
                    "Close ENTER", "Close=0", "Unload=Succeeded", "NativeOpen=0", "NativeConnect=0",
                    "NativeFilter=0", "NativeRead status=16 count=0 timeout=0", WRITE]
    require(trace[:9] == expected_start and trace[9:21] == expected_end, "Unexpected lifecycle/write trace")
    require(len(trace) >= 27, "Missing native RX/cleanup trace")
    match = re.fullmatch(r"NativeRead status=(0|9) count=(\d+) timeout=100", trace[21])
    require(match is not None, "Unexpected read result")
    count = int(match[2])
    require(1 <= count <= 16 and (match[1] != "9" or count < 16), "Invalid partial read count")
    require(len(trace) == 22 + count + 4 and trace[-4:] ==
            ["NativeStopFilter=0", "NativeDisconnect=0", "NativeClose=0", "NativeUnload=Succeeded"],
            "Unexpected native trace tail")
    frames = []
    for slot, line in enumerate(trace[22:-4]):
        m = re.fullmatch(r"NativeRX slot=(\d+) status=(0|9) protocol=5 flags=0 tx=0 timestamp=(\d+) size=9 extra=(0|9) raw=([0-9A-F]{18}) admission=pending", line)
        require(m is not None and int(m[1]) == slot and m[2] == match[1] and
                int(m[3]) <= 0xffffffff, "Invalid native RX metadata")
        frames.append(m[5])
    require(frames == child.get("RawFrames") and len(set(frames)) == len(frames), "Raw copies/duplicates disagree")
    require(frames[-1] == TERMINAL and all(f.startswith("0000054381") and
                f[10:16] != "000000" for f in frames[:-1]), "Invalid EBCM record/terminal sequence")
    # Do not interpret code/status bytes here: existing C# reader is the decoder.
    output = "\n".join(["J2534Diag.GmModuleEvidence/1", "Origin=SavedEvidence", "VIN=" + VIN,
                         "Source=Collected EBCM session " + nonce + "; runtime=" + BUILD,
                         "SourceSHA256=" + digest, "Module=EBCM"] +
                        ["RX=" + f + ";00000000" for f in frames]) + "\n"
    audit = {"archive_sha256": digest, "nonce": nonce, "recorded_runtime": BUILD,
             "recorded_worker_pid": child["ProcessId"], "raw_frames": frames,
             "consistency": "PASS", "output_origin": "SavedEvidence",
             "limits": "Recorded claims only; no ECU authentication, current/history interpretation, physical release or shutdown-cause proof."}
    return output, audit


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("--expected-sha256", required=True)
    parser.add_argument("--nonce", required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    try:
        with args.archive.open("rb") as stream:
            archive = stream.read(LIMIT + 1)
        output, audit = recover(archive, args.expected_sha256, args.nonce)
        # Exclusive create: never overwrite source, reports or recovery receipts.
        with args.output.open("x", encoding="utf-8", newline="\n") as stream:
            stream.write(output)
        audit["output_sha256"] = hashlib.sha256(output.encode()).hexdigest()
        print(json.dumps(audit, indent=2))
        return 0
    except (ValueError, OSError, KeyError, TypeError, zipfile.BadZipFile, RecursionError) as error:
        print("Evidence refused: " + str(error), file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
