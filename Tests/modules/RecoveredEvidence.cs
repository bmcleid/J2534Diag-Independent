using System;
using System.IO;
using J2534Diag;

internal static class RecoveredEvidence
{
    static int Main(string[] args)
    {
        var original=File.ReadAllBytes(args[0]);
        var file=GmModuleEvidenceFile.Read(args[0]);
        if(file.FileSha256!="90efcc6f26ecd0d87c6334cf479670d0ea3cabbb868210a2596b99999700363b" ||
            file.Origin!="SavedEvidence" || file.RecordedVin!="3GYFNEE31CS519173" ||
            file.RecordedSourceSha256!="4add133c76a46553c67f7d84621e294d9f85d3579396e5015ce77cd902560363" ||
            !file.Result.Complete || !file.Result.TerminalObserved || file.Result.Module!="EBCM" ||
            file.Result.RawFrames.Count!=2 || file.Result.Codes.Count!=1 ||
            file.Result.Codes[0].Code!="B3902-00" || file.Result.Codes[0].RawStatus!=0xD3)
            throw new Exception("Recovered evidence disagrees with existing product reader.");
        string review=file.ReviewText();
        if(!review.Contains("historical row") || !review.Contains("raw status meanings unverified") ||
            !review.Contains("does not authenticate module identity") ||
            !System.Linq.Enumerable.SequenceEqual(original,File.ReadAllBytes(args[0])))
            throw new Exception("Provenance/limits/source preservation mismatch.");
        Console.WriteLine("PASS recovered original archive output through unchanged production evidence reader/parser; B3902-00/rawD3/terminal/SavedEvidence/provenance/limits/source preservation.");
        return 0;
    }
}
