"""Focused new offline recovery checks against an owner-supplied archive.

The private archive is an explicit argument and is never checked into Git.
Mutation cases are synthetic and do not alter the original evidence.
"""
import copy
import hashlib
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import zipfile
from recover_ebcm_evidence import recover, BUILD

NONCE = "890731f3fe0843e89822045a9ae16fe9"
DIGEST = "4add133c76a46553c67f7d84621e294d9f85d3579396e5015ce77cd902560363"


def main():
    original = Path(sys.argv[1]).read_bytes()
    output, audit = recover(original, DIGEST, NONCE)
    assert audit["raw_frames"] == ["0000054381B90200D3", "0000054381000000F3"]
    assert output.startswith("J2534Diag.GmModuleEvidence/1\nOrigin=SavedEvidence\n")
    assert hashlib.sha256(output.encode()).hexdigest() == "90efcc6f26ecd0d87c6334cf479670d0ea3cabbb868210a2596b99999700363b"
    print("PASS original corrected archive and exact SavedEvidence output")
    with zipfile.ZipFile(io.BytesIO(original)) as z:
        members = {n: z.read(n) for n in z.namelist()}

    def pack(values):
        stream = io.BytesIO()
        with zipfile.ZipFile(stream, "w", zipfile.ZIP_DEFLATED) as z:
            for name, data in values.items():
                z.writestr(name, data)
        return stream.getvalue()

    def refuse(label, values=None, nonce=NONCE, archive=None, digest=None):
        data = archive if archive is not None else pack(values)
        try:
            recover(data, digest or hashlib.sha256(data).hexdigest(), nonce)
        except (ValueError, KeyError, zipfile.BadZipFile):
            print("PASS rejects " + label)
        else:
            raise AssertionError("Accepted " + label)

    def change_json(name, action):
        values = members.copy()
        value = json.loads(values[name])
        action(value)
        values[name] = json.dumps(value).encode()
        return values

    plan = NONCE + ".plan.json"
    outcome = plan + ".outcome.json"
    child = NONCE + ".worker-output.txt"
    refuse("archive hash mismatch", archive=original, digest="0" * 64)
    refuse("old failed session", members, nonce="ffdd3939100842ce90c7198fc7e1cc94")
    refuse("forged parent completion", change_json(outcome, lambda x: x.update(Outcome="TransportError")))
    refuse("child/parent disagreement", change_json(child, lambda x: x.update(ProcessId=1)))
    refuse("absent consent", change_json(plan, lambda x: x["Request"].update(ReadConsent=False)))
    refuse("wrong module", change_json(plan, lambda x: x["Request"].update(Module="BCM")))
    refuse("changed provider pin", change_json(plan, lambda x: x["Request"].update(ReviewedProviderSha256="0" * 64)))
    refuse("unresolved child exit", change_json(outcome, lambda x: x.update(ChildExited=False)))
    values = members.copy()
    del values["EBCM-qualification-" + BUILD + ".attempt-used"]
    refuse("missing attempt receipt", values)
    values = members.copy()
    values[NONCE + ".dirty"] = b"unresolved"
    refuse("dirty marker", values)
    values = members.copy()
    values["../outside"] = b"no extraction"
    refuse("path traversal member", values)
    values = members.copy()
    values[child] = values[child].replace(b'{', b'{"Nonce":"duplicate",', 1)
    refuse("duplicate JSON field", values)
    values = members.copy()
    values["oversized"] = b"x" * 65537
    refuse("oversized member", values)

    # Change every saved copy together: cross-copy agreement must not bypass
    # the native metadata, request and terminal guards.
    for label, old, new in [
        ("consistent RX metadata forgery", "protocol=5 flags=0", "protocol=5 flags=1"),
        ("consistent extra transmit", "NativeWrite status=0 count=1", "NativeWrite status=0 count=2"),
        ("consistent missing terminal", "0000054381000000F3", "0000054381000000F2"),
        ("consistent source substitution", "0000054381B90200D3", "0000054181B90200D3"),
    ]:
        values = {n: b.replace(old.encode(), new.encode()) for n, b in members.items()}
        refuse(label, values)

    with tempfile.TemporaryDirectory() as directory:
        dest = Path(directory) / "existing.module.txt"
        dest.write_bytes(b"preserve me")
        result = subprocess.run([sys.executable, str(Path(__file__).with_name("recover_ebcm_evidence.py")),
                                 sys.argv[1], "--expected-sha256", DIGEST, "--nonce", NONCE,
                                 "--output", str(dest)], capture_output=True)
        assert result.returncode == 1 and dest.read_bytes() == b"preserve me"
    assert Path(sys.argv[1]).read_bytes() == original
    print("PASS exclusive output/source preservation")


if __name__ == "__main__":
    main()
