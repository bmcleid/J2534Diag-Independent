using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace J2534Diag
{
    // Immutable file/registration observation. This is NOT adapter serial or ECU
    // authentication. Physical use still requires the separately scoped worker.
    public sealed class GmModuleProvider
    {
        public const string TopdonSha256="0f72cc582305d358aa935ff5fca7264bfebbae7636891f24755bc0fcbdf12b95";
        public const string Registration="SOFTWARE\\PassThruSupport.04.04\\AA-RLink";
        public string Path {get;private set;}
        public string Sha256 {get;private set;}
        public bool IsFixture {get;private set;}
        private readonly Func<string> _registration;
        private readonly DateTime _observed;
        private GmModuleProvider(string path,string hash,bool fixture,Func<string> registration)
        {Path=System.IO.Path.GetFullPath(path);Sha256=hash.ToLowerInvariant();IsFixture=fixture;_registration=registration;_observed=DateTime.UtcNow;}
        public static GmModuleProvider CaptureTopdon()
        {
            if(Environment.OSVersion.Platform!=PlatformID.Win32NT || !Environment.Is64BitProcess)
                throw new PlatformNotSupportedException("Registered TOPDON binding requires x64 Windows.");
            return Capture(ReadInstalledRegistration,TopdonSha256,false);
        }
        private static string ReadInstalledRegistration()
        {
            using(var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64))
            using(var key=root.OpenSubKey(Registration,false)) {
                if(key==null)throw new InvalidDataException("The reviewed AA-RLink registration is absent.");
                var path=key.GetValue("FunctionLibrary") as string;
                if(string.IsNullOrWhiteSpace(path))throw new InvalidDataException("No registered FunctionLibrary.");
                return path;
            }
        }
        internal static GmModuleProvider CaptureQualificationRegistration(Func<string> read,string hash)
        {return Capture(read,hash,true);}
        internal static GmModuleProvider Fixture(string path,string hash)
        {return Capture(()=>path,hash,true);}
        private static GmModuleProvider Capture(Func<string> read,string hash,bool fixture)
        {
            if(read==null || hash==null || hash.Length!=64 || !hash.All(Uri.IsHexDigit))throw new ArgumentException("Require a reviewed SHA256 and registration reader.");
            string path=read();
            if(string.IsNullOrWhiteSpace(path) || !System.IO.Path.IsPathRooted(path) ||
                !string.Equals(System.IO.Path.GetExtension(path),".dll",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Registration must resolve to an absolute DLL path.");
            if(fixture && !string.Equals(System.IO.Path.GetFileName(path),"mock-gm-module.dll",StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Qualification requires the named compiled fake.");
            if(!fixture && !hash.Equals(TopdonSha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Physical provider is not the reviewed V1.17 bytes.");
            var value=new GmModuleProvider(path,hash,fixture,read);
            using(var file=new FileStream(value.Path,FileMode.Open,FileAccess.Read,FileShare.Read))value.Revalidate(file);
            return value;
        }
        internal void Verify()
        {using(var file=new FileStream(Path,FileMode.Open,FileAccess.Read,FileShare.Read))Revalidate(file);}
        internal void Revalidate(FileStream lockedFile)
        {
            if(DateTime.UtcNow<_observed || DateTime.UtcNow-_observed>TimeSpan.FromMinutes(2))throw new InvalidDataException("Provider observation expired.");
            string current=_registration();
            if(string.IsNullOrWhiteSpace(current) || !System.IO.Path.IsPathRooted(current) ||
                !string.Equals(System.IO.Path.GetFullPath(current),Path,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Provider registration changed.");
            if(lockedFile==null || !string.Equals(System.IO.Path.GetFullPath(lockedFile.Name),Path,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Wrong locked provider file.");
            lockedFile.Position=0;
            string actual;using(var hash=SHA256.Create())actual=BitConverter.ToString(hash.ComputeHash(lockedFile)).Replace("-","");
            if(!actual.Equals(Sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Provider bytes changed.");
            lockedFile.Position=0;
        }
    }
}
