# MSIX Packaging Instructions for FlowVoice

## Prerequisites
- Visual Studio 2022 with Windows Application Packaging Project
- Windows 10/11 SDK
- (Optional) Code signing certificate for production

## Option 1: Using Visual Studio

1. Open FlowVoice.sln in Visual Studio 2022
2. Right-click the solution and select "Add > New Project"
3. Search for "Windows Application Packaging Project" and add it
4. Name it "FlowVoice.Package"
5. Right-click the Package project > Add > Reference
6. Select FlowVoice.App project
7. Right-click the Package project > Publish > Create App Packages
8. Follow the wizard to create an MSIX package

## Option 2: Using MSBuild and MakeAppx

### Build the application
```powershell
dotnet publish src/FlowVoice.App/FlowVoice.App.csproj -c Release -r win-x64 --self-contained false
```

### Create MSIX package structure
```powershell
# Create package structure
mkdir msix-package
mkdir msix-package\Assets

# Copy published files
xcopy /E /I src\FlowVoice.App\bin\Release\net8.0-windows\win-x64\publish msix-package

# Copy manifest
copy packaging\Package.appxmanifest msix-package\

# Add placeholder assets (replace with real images)
# You need PNG files: StoreLogo.png, Square150x150Logo.png, Square44x44Logo.png
```

### Build MSIX with MakeAppx.exe
```powershell
# MakeAppx is typically located at:
# C:\Program Files (x86)\Windows Kits\10\bin\<SDK Version>\x64\makeappx.exe

makeappx pack /d msix-package /p FlowVoice.msix
```

### Sign the package (required for installation)
```powershell
# For testing, create a test certificate:
New-SelfSignedCertificate -Type Custom -Subject "CN=FlowVoice Test" `
  -KeyUsage DigitalSignature -FriendlyName "FlowVoice Test Certificate" `
  -CertStoreLocation "Cert:\CurrentUser\My" `
  -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")

# Export certificate
$cert = Get-ChildItem -Path Cert:\CurrentUser\My | Where-Object {$_.Subject -match "FlowVoice Test"}
Export-Certificate -Cert $cert -FilePath FlowVoiceTest.cer

# Sign the package
# SignTool is typically at: C:\Program Files (x86)\Windows Kits\10\bin\<SDK Version>\x64\signtool.exe
signtool sign /fd SHA256 /a /f FlowVoiceTest.pfx /p YourPassword FlowVoice.msix
```

### Install the certificate (one-time, for testing)
```powershell
# Install to Trusted Root Certification Authorities
Import-Certificate -FilePath FlowVoiceTest.cer -CertStoreLocation Cert:\LocalMachine\Root
```

### Install the MSIX
```powershell
Add-AppxPackage FlowVoice.msix
```

## For Production Release

1. Obtain a code signing certificate from a trusted CA (DigiCert, Sectigo, etc.)
2. Sign the MSIX with your production certificate
3. Distribute via Microsoft Store or direct download
4. Users will need to trust your certificate or install it from a trusted CA

## Assets Required

Create the following PNG files in `msix-package\Assets\`:
- StoreLogo.png (50x50)
- Square150x150Logo.png (150x150)
- Square44x44Logo.png (44x44)

Use your FlowVoice branding for these images.

## Uninstall

```powershell
Remove-AppxPackage FlowVoice_1.0.0.0_x64__<PublisherId>
```

Or use Settings > Apps > FlowVoice > Uninstall
