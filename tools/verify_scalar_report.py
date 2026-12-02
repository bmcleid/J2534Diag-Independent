"""Offline check of original received Mode01 bytes against saved scalar values.

This checks application decoding consistency, not physical sensor calibration or
capture completeness. Legacy reports without raw evidence remain unverified.
"""
import argparse
import csv
import hashlib
import json
import math
import re
from pathlib import Path


def verify(path):
    data = Path(path).read_bytes()
    checked = unavailable = 0
    errors = []
    with Path(path).open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.DictReader(stream)
        expected = "Utc,SessionId,Event,Build,ExecutableSHA256,ConnectionMode,VIN,ResponseSource,PID,Name,Unit,Value,Freshness,AgeMs,ReceivedHostTicks,Details".split(",")
        if reader.fieldnames != expected:
            raise ValueError("Expected the exact 16-column scalar report header")
        for number, row in enumerate(reader, 1):
            if row["Event"] != "Observation":
                continue
            try:
                if None in row or any(value is None for value in row.values()):
                    raise ValueError("invalid column count")
                fields = {}
                for part in row["Details"].split(";"):
                    if "=" in part:
                        key, value = part.split("=", 1)
                        if key in fields:
                            raise ValueError("duplicate detail field")
                        fields[key] = value
                if fields.get("RawEvidence") in (None, "Unavailable"):
                    if "RawFrameHex" in fields or "RxStatus" in fields:
                        raise ValueError("raw fields without received evidence marker")
                    unavailable += 1
                    continue
                if fields["RawEvidence"] != "ReceivedFrame":
                    raise ValueError("unknown evidence marker")
                if fields["RawFormat"] != "CAN-ID-BE32+ISO-TP-single-frame":
                    raise ValueError("unknown raw format")
                raw = fields["RawFrameHex"]
                if not re.fullmatch(r"(?:[0-9A-F]{2}){8,12}", raw):
                    raise ValueError("invalid frame hex/length")
                frame = bytes.fromhex(raw)
                if not re.fullmatch(r"0x[0-9A-F]{8}", fields["RxStatus"]):
                    raise ValueError("invalid RxStatus")
                status = int(fields["RxStatus"], 16)
                if status & ~0x100:
                    raise ValueError("unsupported receive status")
                identifier = int.from_bytes(frame[:4], "big")
                extended = bool(status & 0x100)
                valid_id = identifier & 0xFFFFFF00 == 0x18DAF100 if extended else 0x7E8 <= identifier <= 0x7EF
                if not valid_id or not 3 <= frame[4] <= 7 or len(frame) < 5 + frame[4]:
                    raise ValueError("invalid response identifier or single frame")
                protocol = fields["Protocol"]
                if protocol == "Mode01":
                    if frame[5] != 0x41:
                        raise ValueError("expected positive Mode01 response")
                    pid, offset = frame[6], 7
                elif protocol == "UDS-F4 (mapping unverified)":
                    if frame[5:7] != b"\x62\xf4":
                        raise ValueError("expected labelled UDS-F4 response")
                    pid, offset = frame[7], 8
                else:
                    raise ValueError("unknown protocol")
                source = f"0x{identifier:08X}" if extended else f"0x{identifier:03X}"
                if row["ResponseSource"] != source + " / " + protocol or row["PID"] != f"{pid:02X}":
                    raise ValueError("source/PID differs from received frame")
                width = 2 if pid == 0x0C else 1 if pid in (6, 7, 8, 9, 0x11) else 0
                if not width or frame[4] != offset - 5 + width:
                    raise ValueError("invalid PID/response width")
                if protocol != "Mode01":
                    # Bytes can be retained without promoting the unverified UDS mapping.
                    unavailable += 1
                    continue
                value = float(row["Value"])
                if pid == 0x0C:
                    decoded = int.from_bytes(frame[offset:offset + 2], "big") / 4
                elif pid == 0x11:
                    decoded = frame[offset] * 100 / 255
                else:
                    decoded = (frame[offset] - 128) * 100 / 128
                if not math.isfinite(value) or not math.isclose(value, decoded, rel_tol=0, abs_tol=1e-12):
                    raise ValueError(f"decoded {decoded!r} differs from exported {value!r}")
                checked += 1
            except (KeyError, ValueError, IndexError) as error:
                errors.append({"record": number, "error": str(error)})
    return {"sha256": hashlib.sha256(data).hexdigest(), "verified_mode01_observations": checked,
            "unverified_observations": unavailable, "errors": errors,
            "status": "FAIL" if errors else "PASS" if checked and not unavailable else "INCOMPLETE",
            "scope": "received-byte/decoded-value consistency; not sensor calibration or losslessness"}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("report")
    args = parser.parse_args()
    result = verify(args.report)
    print(json.dumps(result, indent=2))
    raise SystemExit(1 if result["errors"] else 0 if result["status"] == "PASS" else 2)
