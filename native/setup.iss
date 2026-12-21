[Setup]
AppId=SynapseStudio3
AppName=Synapse Studio
AppVersion=3.1.0
DefaultDirName={localappdata}\Programs\SynapseStudio3
PrivilegesRequired=lowest
OutputDir=installer
OutputBaseFilename=SynapseStudio-3.1.0-Setup
SetupIconFile=..\synapse.ico
UninstallDisplayIcon={app}\SynapseStudio.exe
ArchitecturesAllowed=x64compatible
Compression=lzma2
WizardStyle=modern

[Files]
Source: "out\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion
[Icons]
Name: "{userprograms}\Synapse Studio"; Filename: "{app}\SynapseStudio.exe"
