"""Corrupt exported evidence, not the decoder, to test independent detection."""
import csv
import importlib.util
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("verify_scalar_report", ROOT / "tools/verify_scalar_report.py")
verifier = importlib.util.module_from_spec(spec)
spec.loader.exec_module(verifier)


class VerifierTests(unittest.TestCase):
    def result(self, change=None):
        header = "Utc,SessionId,Event,Build,ExecutableSHA256,ConnectionMode,VIN,ResponseSource,PID,Name,Unit,Value,Freshness,AgeMs,ReceivedHostTicks,Details".split(",")
        row = dict.fromkeys(header, "")
        row.update(Event="Observation", ResponseSource="0x7E8 / Mode01", PID="0C", Value="711.5",
                   Details="RawEvidence=ReceivedFrame;RawFrameHex=000007E804410C0B1E0000BB;RxStatus=0x00000000;RawFormat=CAN-ID-BE32+ISO-TP-single-frame;Protocol=Mode01")
        if change:
            change(row)
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "test.csv"
            with path.open("w", newline="", encoding="utf-8-sig") as stream:
                writer = csv.DictWriter(stream, fieldnames=header)
                writer.writeheader()
                writer.writerow(row)
            return verifier.verify(path)

    def test_original_passes(self):
        self.assertEqual(self.result()["verified_mode01_observations"], 1)

    def test_value_corruption(self):
        self.assertEqual(self.result(lambda r: r.update(Value="712"))["status"], "FAIL")

    def test_frame_corruption(self):
        self.assertEqual(self.result(lambda r: r.update(Details=r["Details"].replace("0B1E", "0B1F")))["status"], "FAIL")

    def test_source_corruption(self):
        self.assertEqual(self.result(lambda r: r.update(ResponseSource="0x7E9 / Mode01"))["status"], "FAIL")

    def test_pid_corruption(self):
        self.assertEqual(self.result(lambda r: r.update(PID="06"))["status"], "FAIL")

    def test_unsupported_status(self):
        self.assertEqual(self.result(lambda r: r.update(Details=r["Details"].replace("0x00000000", "0x00400000")))["status"], "FAIL")

    def test_duplicate_raw_field(self):
        self.assertEqual(self.result(lambda r: r.update(Details=r["Details"] + ";RawFrameHex=00"))["status"], "FAIL")

    def test_legacy_incomplete(self):
        self.assertEqual(self.result(lambda r: r.update(Details="old report"))["status"], "INCOMPLETE")

    def test_missing_evidence_explicit(self):
        self.assertEqual(self.result(lambda r: r.update(Details="RawEvidence=Unavailable"))["status"], "INCOMPLETE")

    def test_false_unavailable_marker(self):
        self.assertEqual(self.result(lambda r: r.update(Details=r["Details"].replace("ReceivedFrame", "Unavailable")))["status"], "FAIL")

    def test_truncated_frame(self):
        self.assertEqual(self.result(lambda r: r.update(Details=r["Details"].replace("000007E804410C0B1E0000BB", "000007E804410C0B")))["status"], "FAIL")

    def test_nonfinite_value(self):
        self.assertEqual(self.result(lambda r: r.update(Value="NaN"))["status"], "FAIL")

    def test_uds_bytes_do_not_claim_verified_mapping(self):
        def uds(row):
            row.update(ResponseSource="0x7E8 / UDS-F4 (mapping unverified)",
                       Details=row["Details"].replace("000007E804410C0B1E0000BB", "000007E80562F40C0B1E00BB").replace("Protocol=Mode01", "Protocol=UDS-F4 (mapping unverified)"))
        self.assertEqual(self.result(uds)["status"], "INCOMPLETE")


if __name__ == "__main__":
    unittest.main()
