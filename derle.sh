set -e; cd "$(dirname "$0")"; mkdir -p bin
REF=${REF:-../reference-assemblies/v4.5}  # gerçek .NET Framework 4.5 (github.com/mono/reference-assemblies)
cat > /tmp/rdpsel.rc <<X
1 ICON "assets/logo.ico"
1 24 "assets/app.manifest"
1 VERSIONINFO
FILEVERSION 1,4,0,0
PRODUCTVERSION 1,4,0,0
BEGIN
BLOCK "StringFileInfo"
BEGIN
BLOCK "041F04E6"
BEGIN
VALUE "CompanyName", "Onsel Ozden"
VALUE "FileDescription", "RDP-SEL"
VALUE "FileVersion", "1.4"
VALUE "ProductName", "RDP-SEL"
VALUE "OriginalFilename", "RDP-SEL.exe"
END
END
BLOCK "VarFileInfo"
BEGIN
VALUE "Translation", 0x41F, 1254
END
END
X
x86_64-w64-mingw32-windres --preprocessor=cat -c 1254 -O res -i /tmp/rdpsel.rc -o /tmp/rdpsel.res
mcs -optimize -nostdlib -noconfig -lib:$REF -r:$REF/mscorlib.dll,$REF/System.dll,$REF/System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Security.dll,Microsoft.CSharp.dll,System.IO.Compression.dll -target:winexe -win32res:/tmp/rdpsel.res -resource:assets/logo96.png,logo96.png -resource:assets/logo.ico,logo.ico -out:bin/RDP-SEL.exe src/*.cs
ls -l bin
